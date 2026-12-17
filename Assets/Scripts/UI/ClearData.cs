// 스테이지별 보상과 해금 설정을 담는다. Battle이 남긴 이번 전투 결과는 ClearManager가 읽는다.

using System;
using UnityEngine;

[CreateAssetMenu(fileName = "ClearData", menuName = "Game/Clear Data")]
public sealed class ClearData : ScriptableObject
{
    [NonSerialized] public bool HasResult;
    [NonSerialized] public bool IsFirstClear;
    [NonSerialized] public bool IsFirst;

    [Tooltip("진행 턴")]
    [NonSerialized] public int Turns;
    [Tooltip("현재 체력")]
    [NonSerialized] public int RemainingHp;
    [Tooltip("최대 체력")]
    [NonSerialized] public int MaxHp;
    [Tooltip("획득 골드 (최초)")]
    public int FirstGold;
    [Tooltip("획득 골드")]
    public int Gold;
    [Tooltip("해금 요소")]
    public string[] Unlock;
    [Tooltip("해금 요소 스프라이트")]
    public Sprite[] UnlockSprite;
    [Header("클리어 후 강화 상한")]
    [SerializeField] private bool unlockAllUpgrades;
    [SerializeField, Min(0)] private int swordUpgradeCap;
    [SerializeField, Min(0)] private int spearUpgradeCap;
    [SerializeField, Min(0)] private int gunUpgradeCap;
    [SerializeField, Min(0)] private int magicUpgradeCap;
    [SerializeField, Min(0)] private int healthUpgradeCap;
    [SerializeField, Min(0)] private int moveRangeUpgradeCap;

    public int GetUpgradeLevelCap(UpgradeType type)
    {
        if (unlockAllUpgrades)
            return int.MaxValue;

        return type switch
        {
            UpgradeType.Sword => swordUpgradeCap,
            UpgradeType.Spear => spearUpgradeCap,
            UpgradeType.Gun => gunUpgradeCap,
            UpgradeType.Magic => magicUpgradeCap,
            UpgradeType.Health => healthUpgradeCap,
            UpgradeType.MoveRange => moveRangeUpgradeCap,
            _ => 0
        };
    }

    public void Record(int turns, int remainingHp, int maxHp)
    {
        Turns = turns;
        RemainingHp = remainingHp;
        MaxHp = maxHp;
        HasResult = true;
    }
}
