// 전투 중 BattleItemUi가 선택한 슬롯을 처리한다. 효과가 적용되면 Inventory에서 아이템을 차감한다.

using System;
using UnityEngine;

public class ItemManager : MonoBehaviour
{
    [SerializeField] private Battle battle;
    [SerializeField] private string[] startingItems;
    [SerializeField] private bool useStartingItems = false; // 켜면 장착 안 한 칸에 startingItems를 채움 (전투 씬만 따로 테스트할 때)
    private readonly bool[] usedSlots = new bool[Inventory.equipSlots.Length];
    private int targetingSlot = -1;

    public bool IsTargeting => targetingSlot >= 0;
    public ItemData TargetingItem => GetSlotItem(targetingSlot); // 지금 칸을 고르는 중인 아이템 (없으면 null)
    public event Action SlotsChanged;
    // 대상 선택을 시작하거나 취소할 때만 안내 문구를 갱신한다.
    public event Action TargetingChanged;

    private void Start()
    {
        // 테스트용 시작 아이템은 씬에서 지정한다.
        for (int slot = 0; useStartingItems && startingItems != null && slot < startingItems.Length && slot < usedSlots.Length; slot++)
        {
            string key = startingItems[slot];
            if (Inventory.equipSlots[slot] != null || ItemDatabase.Get(key) == null)
                continue;

            if (Inventory.ItemCount(key) == 0)
                Inventory.ItemPlus(key);
            Inventory.EquipItem(key, slot);
        }

        SlotsChanged?.Invoke();
    }

    public void TestRefresh() // 테스트 창에서 장착 바꿨을 때: 다 쓴 칸 표시 지우고 아이템 칸 다시 그림
    {
        for (int i = 0; i < usedSlots.Length; i++)
            usedSlots[i] = false;

        SlotsChanged?.Invoke();
    }

    public ItemData GetSlotItem(int slot)
    {
        if (slot < 0 || slot >= usedSlots.Length || usedSlots[slot])
            return null;

        string key = Inventory.equipSlots[slot];
        return !string.IsNullOrEmpty(key) && Inventory.ItemCount(key) > 0 ? ItemDatabase.Get(key) : null;
    }

    // 행동 선택 중에만 사용한다. 칸 지정이 필요하면 슬롯만 기억하고 다음 입력을 기다린다.
    public bool ItemUse(int slot)
    {
        if (battle == null)
            return false;

        if (battle.CurrentStep != Battle.Battle_Step.SelectAction)
        {
            UiJuice.Toast("지금은 아이템을 쓸 수 없어요");
            return false;
        }

        bool cancel = targetingSlot == slot;
        CancelTargeting();

        if (slot >= 0 && slot < usedSlots.Length && usedSlots[slot])
        {
            UiJuice.Toast("이번 전투에서 이미 쓴 아이템이에요");
            return false;
        }

        ItemData item = GetSlotItem(slot);
        if (item == null || cancel)
            return false;

        if (item.NeedsTile)
        {
            targetingSlot = slot;
            TargetingChanged?.Invoke();
            return false;
        }

        if (!battle.TryApplyItem(item))
            return false;

        Consume(slot);
        return true;
    }

    public void CancelTargeting()
    {
        if (!IsTargeting)
            return;

        targetingSlot = -1;
        TargetingChanged?.Invoke();
    }

    // 목표 칸을 클릭했을 때 호출된다. 실패하면 다시 고를 수 있고 성공하면 소모 후 승리를 검사한다.
    public void TryUseTarget(int x, int y)
    {
        int slot = targetingSlot;
        ItemData item = GetSlotItem(slot);
        if (item == null)
            return;

        if (!battle.TryApplyItemAt(item, x, y))
        {
            UiJuice.Toast(battle.ItemFailReason(item, x, y));
            return;
        }

        CancelTargeting();
        Consume(slot);
        battle.CheckItemVictory();
    }

    // 사용한 칸을 표시하고 SlotsChanged 이벤트로 UI에 다시 그릴 시점을 알린다.
    private void Consume(int slot)
    {
        BattleRecord.Item(GetSlotItem(slot)); // 테스트 창 기록: 쓴 아이템
        Inventory.UseItem(Inventory.equipSlots[slot], slot);
        usedSlots[slot] = true;
        SlotsChanged?.Invoke();
    }
}
