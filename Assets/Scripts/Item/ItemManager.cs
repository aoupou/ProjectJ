// 전투에서 아이템 쓰기 (BattleItemUi에서 누른 칸). 쓰면 Inventory에서 하나 줄임

using System;
using UnityEngine;

public class ItemManager : MonoBehaviour
{
    [SerializeField] private Battle battle;
    [SerializeField] private string[] startingItems;
    [SerializeField] private bool useStartingItems = false; // 켜면 장착 안 한 칸에 startingItems를 채움 (전투 씬만 따로 테스트할 때)
    private bool[] usedSlots = new bool[Inventory.equipSlots.Length];
    private int targetingSlot = -1;

    public bool IsTargeting => targetingSlot >= 0;
    public ItemData TargetingItem => GetSlotItem(targetingSlot); // 지금 칸을 고르는 중인 아이템 (없으면 null)
    public event Action SlotsChanged;
    // 칸 고르기 시작하거나 취소할 때 알림 (안내 문구 바꾸려고)
    public event Action TargetingChanged;

    private void Start()
    {
        // 테스트용 시작 아이템은 씬에서 넣음
        for (int slot = 0; useStartingItems && startingItems != null && slot < startingItems.Length && slot < usedSlots.Length; slot++)
        {
            string key = startingItems[slot];
            if (Inventory.equipSlots[slot] != null || ItemDatabase.Get(key) == null)
            {
                continue;
            }

            if (Inventory.ItemCount(key) == 0)
            {
                Inventory.ItemPlus(key);
            }
            Inventory.EquipItem(key, slot);
        }

        if (SlotsChanged != null)

        {

            SlotsChanged();

        }
    }

    public void TestRefresh() // 테스트 창에서 장착 바꿨을 때: 다 쓴 칸 표시 지우고 아이템 칸 다시 그림
    {
        for (int i = 0; i < usedSlots.Length; i++)
        {
            usedSlots[i] = false;
        }

        if (SlotsChanged != null)

        {

            SlotsChanged();

        }
    }

    public ItemData GetSlotItem(int slot)
    {
        if (slot < 0 || slot >= usedSlots.Length || usedSlots[slot])
        {
            return null;
        }

        string key = Inventory.equipSlots[slot];
        if (string.IsNullOrEmpty(key) || Inventory.ItemCount(key) <= 0)
        {
            return null; // 비었거나 다 씀
        }
        return ItemDatabase.Get(key);
    }

    // 행동 고를 때만 씀. 칸 골라야 하는 아이템이면 슬롯만 기억하고 클릭 기다림
    public bool ItemUse(int slot)
    {
        if (battle == null)
        {
            return false;
        }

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
        {
            return false;
        }

        if (item.NeedsTile)
        {
            targetingSlot = slot;
            if (TargetingChanged != null)
            {
                TargetingChanged();
            }
            return false;
        }

        if (!battle.TryApplyItem(item))
        {
            return false;
        }

        Consume(slot);
        return true;
    }

    public void CancelTargeting()
    {
        if (!IsTargeting)
        {
            return;
        }

        targetingSlot = -1;
        if (TargetingChanged != null)
        {
            TargetingChanged();
        }
    }

    // 칸 눌렀을 때 불림. 실패하면 다시 고르고, 성공하면 아이템 줄이고 이겼는지 확인
    public void TryUseTarget(int x, int y)
    {
        int slot = targetingSlot;
        ItemData item = GetSlotItem(slot);
        if (item == null)
        {
            return;
        }

        if (!battle.TryApplyItemAt(item, x, y))
        {
            UiJuice.Toast(battle.ItemFailReason(item, x, y));
            return;
        }

        CancelTargeting();
        Consume(slot);
        battle.CheckItemVictory();
    }

    // 쓴 칸 표시하고 SlotsChanged로 UI 다시 그리라고 알림
    private void Consume(int slot)
    {
        BattleRecord.Item(GetSlotItem(slot)); // 테스트 창 기록: 쓴 아이템
        Inventory.UseItem(Inventory.equipSlots[slot], slot);
        usedSlots[slot] = true;
        if (SlotsChanged != null)
        {
            SlotsChanged();
        }
    }
}
