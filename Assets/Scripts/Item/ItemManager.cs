using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemManager : MonoBehaviour
{
    [SerializeField] private Battle battle;
    [SerializeField] private string[] startingItems;
    [SerializeField] private bool useStartingItems = false; // 켜면 장착 안 한 칸에 startingItems를 채움 (전투 씬만 따로 테스트할 때)
    private readonly bool[] usedSlots = new bool[Inventory.equipSlots.Length];
    private readonly Dictionary<Vector2Int, int> traps = new Dictionary<Vector2Int, int>();
    private int targetingSlot = -1;

    public bool IsTargeting => targetingSlot >= 0;
    public ItemData TargetingItem => GetSlotItem(targetingSlot); // 지금 칸을 고르는 중인 아이템 (없으면 null)
    public event Action SlotsChanged;

    private void Start()
    {
        // Keep the sample battle loadout configurable in the scene.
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

        if (!CanUse(item)) // 지금 못 쓰는 아이템 (예: 복구할 칸이 없는 포스트잇)
        {
            UiJuice.Toast("복구할 칸이 없어요");
            return false;
        }

        if (item.NeedsTile)
        {
            targetingSlot = slot;
            return false;
        }

        if (!battle.TryApplyItem(item))
            return false;

        Consume(slot);
        return true;
    }

    public bool CanUse(ItemData item) // 지금 쓸 수 있는 아이템인지
    {
        if (item.effectType == ItemEffectType.PostIt && !battle.HasCollapsedTile) // 복구할 칸이 없으면 포스트잇 못 씀
        {
            return false;
        }

        return true;
    }

    public void CancelTargeting() => targetingSlot = -1;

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

    private void Consume(int slot)
    {
        BattleRecord.Item(GetSlotItem(slot)); // 테스트 창 기록: 쓴 아이템
        Inventory.UseItem(Inventory.equipSlots[slot], slot);
        usedSlots[slot] = true;
        SlotsChanged?.Invoke();
    }

    public bool TryPlaceTrap(ItemData item, Vector2Int tile, Vector3 position, float tileSize)
    {
        if (traps.ContainsKey(tile))
            return false;

        traps.Add(tile, item.value);

        // 판 위 그림: 폴라로이드 아이콘 말고 연필깎이만 오려낸 그림 (Resources/Traps/아이템키), 없으면 아이콘
        Sprite trapSprite = Resources.Load<Sprite>("Traps/" + item.name);

        if (trapSprite == null)
            trapSprite = item.icon;

        if (trapSprite != null)
        {
            var marker = new GameObject("Sharpener");
            marker.transform.SetParent(transform);
            marker.transform.position = position;
            float iconSize = Mathf.Max(trapSprite.bounds.size.x, trapSprite.bounds.size.y);
            marker.transform.localScale = Vector3.one * (tileSize * BattleObjects.ObjectSize / iconSize); // 칸의 0.9배
            SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = trapSprite;
            renderer.sortingOrder = 2;
        }
        return true;
    }

    public void TriggerTrap(int x, int y)
    {
        // The trap stays on the tile for the rest of the battle.
        if (traps.TryGetValue(new Vector2Int(x, y), out int damage))
            battle.ApplyTrapDamage(damage);
    }
}
