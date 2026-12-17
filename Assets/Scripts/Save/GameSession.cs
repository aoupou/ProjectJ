// 현재 플레이의 저장 내용을 보관한다. 상점과 강화 화면, 전투 결과가 이곳을 통해 SaveManager에 변경을 맡긴다.

using UnityEngine;
using System;
using System.Collections.Generic;

public static class GameSession 
{
    private const int UpgradeTypeCount = (int)UpgradeType.MoveRange + 1;
    private static SaveData data;
    // 첫 조회에서만 파일을 읽고 이후에는 메모리에 보관한 값을 사용한다.
    private static SaveData Data => data ??= SaveManager.Load();
    public static int Beads => Data.beads;
    public static int PlayerMaxHp =>
        GetPlayerMaxHp(CharacterDatabase.Get(CharacterDatabase.PlayerKey), 10);

    public static int GetPlayerMaxHp(CharacterData playerData, int fallbackHp) =>
        Data.PlayerMaxHp > 0 ? Data.PlayerMaxHp :
        Upgrade.GetPlayerMaxHp(playerData, fallbackHp, GetUpgradeLevel(UpgradeType.Health));
    public static event Action<int> BeadsChanged;

    public static int GetPlayerMoveRange(CharacterData playerData, int fallbackMoveRange) =>
        Data.Moverange > 0 ? Data.Moverange :
        Upgrade.GetPlayerMoveRange(playerData, fallbackMoveRange, GetUpgradeLevel(UpgradeType.MoveRange));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        // 새 실행 새션에서 처음 접근할 때 저장 파일을 다시 읽음
        data = null;
        BeadsChanged = null;
    }
    public static int GetUpgradeLevel(UpgradeType type)
    {
        int index = (int)type;
        int[] levels = Data.upgradeLevels;


        if (levels == null || index < 0 || index >= levels.Length)
            return 0;

        return Math.Max(0, levels[index]);
    }
    public static void AddBeads(int amount)
    {
        var wallet = new BeadWallet(Beads);
        wallet.Add(amount);
        SaveWallet(wallet);
    }
    public static bool TrySpendBeads(int amount)
    {
        var wallet = new BeadWallet(Beads);
        if (!wallet.TrySpend(amount))
            return false;

        if (amount > 0)
            SaveWallet(wallet);

        return true;
    }
    // 상품 표시와 결제에서 같은 해금 조건을 쓴다. 실제 결제에는 상점 입장 조건도 필요하다.
    public static bool IsItemUnlocked(ItemData item) =>
        item != null && (item.unlockStage <= 1 || IsStageCleared($"Stg{item.unlockStage}"));

    public static bool CanBuyItem(ItemData item) =>
        item != null && IsStageCleared("Stg1") && IsItemUnlocked(item);

    // 상점에서 결제할 때 아이템 수량과 남은 구슬을 한 번에 저장한다.
    public static bool TryBuyItem(ItemData item)
    {
        if (!CanBuyItem(item))
            return false;

        var wallet = new BeadWallet(Beads);
        if (!wallet.TrySpend(item.price))
            return false;

        SaveItemCount(item.name, checked(GetItemCount(item.name) + 1), wallet.Balance);
        return true;
    }

    public static int GetItemCount(string key)
    {
        List<SavedItem> inventory = Data.inventory;
        int index = inventory?.FindIndex(item => item.key == key) ?? -1;
        return index >= 0 ? inventory[index].count : 0;
    }

    public static void ChangeItemCount(string key, int amount)
    {
        int count = checked(GetItemCount(key) + amount);
        SaveItemCount(key, count, Beads);
    }

    public static void ClearItems()
    {
        SaveData updatedData = Data.Copy();
        updatedData.inventory = null;
        SaveAndApply(updatedData, notifyBeadsChanged: false);
    }

    // 저장에 실패해도 기존 목록은 그대로 남도록 별도의 목록에 변경을 적용한다.
    private static void SaveItemCount(string key, int count, int remainingBeads)
    {
        var inventory = Data.inventory == null
            ? new List<SavedItem>()
            : new List<SavedItem>(Data.inventory);

        int index = inventory.FindIndex(item => item.key == key);
        if (index >= 0)
            inventory.RemoveAt(index);
        if (count > 0)
            inventory.Add(new SavedItem { key = key, count = count });

        SaveData updatedData = Data.Copy();
        updatedData.inventory = inventory;
        updatedData.beads = remainingBeads;
        SaveAndApply(updatedData, notifyBeadsChanged: remainingBeads != Beads);
    }

    public static void SaveWallet(BeadWallet updatedWallet)
    {
        SaveData updatedData = Data.Copy();
        updatedData.beads = updatedWallet.Balance;
        SaveAndApply(updatedData);
    }
    // 강화 비용과 새 레벨을 함께 기록한다. 체력이나 이동력이 오르면 해당 능력치도 계산한다.
    public static void SaveUpgradeResult(
        UpgradeType type, int remainingBeads, int level)
    {
        int[] previousLevels = Data.upgradeLevels;
        var updatedLevels = new int[Math.Max(
            UpgradeTypeCount, previousLevels?.Length ?? 0)];

        if (previousLevels != null)
            Array.Copy(previousLevels, updatedLevels, previousLevels.Length);

        updatedLevels[(int)type] = level;
        int maxHp = PlayerMaxHp;
        if (type == UpgradeType.Health && level > GetUpgradeLevel(type))
            maxHp = Upgrade.GetPlayerMaxHp(CharacterDatabase.Get(CharacterDatabase.PlayerKey), 10, level);

        int moveRange = Data.Moverange;
        if (type == UpgradeType.MoveRange && level > GetUpgradeLevel(type))
            moveRange = Upgrade.GetPlayerMoveRange(CharacterDatabase.Get(CharacterDatabase.PlayerKey), 1, level);

        SaveData updatedData = Data.Copy();
        updatedData.beads = remainingBeads;
        updatedData.PlayerMaxHp = maxHp;
        updatedData.Moverange = moveRange;
        updatedData.upgradeLevels = updatedLevels;
        SaveAndApply(updatedData);
    }
    public static int GetUnlockedUpgradeLevel(UpgradeType type)
    {
        if (!IsStageCleared("Stg1"))
            return 0;

        int maxLevel = 0;
        foreach (string stageId in Data.clearedStageIds)
        {
            if (string.IsNullOrEmpty(stageId))
                continue;

            ClearData clearData = Resources.Load<ClearData>($"ClearData/{stageId}");
            if (clearData != null)
                maxLevel = Math.Max(maxLevel, clearData.GetUpgradeLevelCap(type));
        }

        return maxLevel;
    }

    public static int GetRequiredStageForUpgrade(UpgradeType type, int targetLevel)
    {
        for (int stageNumber = 1; stageNumber <= 4; stageNumber++)
        {
            ClearData clearData = Resources.Load<ClearData>($"ClearData/Stg{stageNumber}");
            if (clearData != null && clearData.GetUpgradeLevelCap(type) >= targetLevel)
                return stageNumber;
        }

        return 0;
    }

    public static bool IsStageCleared(string stageId)
    {
        return !string.IsNullOrEmpty(stageId)
            && Data.clearedStageIds != null
            && Array.IndexOf(Data.clearedStageIds, stageId) >= 0;
    }

    // Battle이 승리 후 호출한다. 이미 깬 스테이지는 다시 추가하지 않는다.
    public static void RecordStageClear(string stageId)
    {
        if (string.IsNullOrEmpty(stageId) || IsStageCleared(stageId))
            return;

        string[] clearedStages = Data.clearedStageIds ?? Array.Empty<string>();
        var updatedStages = new string[clearedStages.Length + 1];
        Array.Copy(clearedStages, updatedStages, clearedStages.Length);
        updatedStages[clearedStages.Length] = stageId;

        SaveData updatedData = Data.Copy();
        updatedData.clearedStageIds = updatedStages;
        SaveAndApply(updatedData);
    }

    public static void ResetForTest() // 테스트 버튼용: 구슬 0, 강화 전부 0강, 최대 HP 기본값
    {
        SaveAndApply(new SaveData
        {
            upgradeLevels = new int[UpgradeTypeCount]
        });
    }

    // 파일 쓰기가 성공한 뒤에만 현재 데이터와 화면을 갱신한다. 구슬 알림이 필요하면 구독한 UI에 새 잔액을 보낸다.
    private static void SaveAndApply(SaveData updatedData, bool notifyBeadsChanged = true)
    {
        SaveManager.Save(updatedData);
        data = updatedData;
        if (notifyBeadsChanged)
            BeadsChanged?.Invoke(updatedData.beads);
    }
}
