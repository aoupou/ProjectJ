// EnchantManager가 요청한 강화를 검사한다. 조건이 맞으면 GameSession에 새 레벨과 잔액을 넘긴다.

using System.Collections.Generic;
using UnityEngine;
using System;
using System.IO;

public enum UpgradeType
{
    Sword = 0,
    Spear = 1,
    Gun = 2,
    Magic = 3,
    Health = 4,
    MoveRange = 5,
}
public enum UpgradeResult
{
    Success,
    Failed,
    NotEnoughBeads,
    MaxLevel,
    InvalidRule,
    SaveFailed,
    Locked
}
public sealed class Upgrade : MonoBehaviour
{
    private static readonly int[] HealthBonusByLevel = { 0, 5, 10, 15 };

    public static int GetPlayerMaxHp(CharacterData playerData, int fallbackHp, int healthLevel)
    {
        int startingHp = Mathf.Max(1, playerData != null ? playerData.hp : fallbackHp);
        int baseMaxHp = Mathf.Max(startingHp, playerData != null ? playerData.maxHp : 0);
        int index = Mathf.Clamp(healthLevel, 0, HealthBonusByLevel.Length - 1);
        return baseMaxHp + HealthBonusByLevel[index];
    }
    public static int GetPlayerMoveRange(CharacterData playerData, int fallbackMoveRange, int moveRangeLevel)
    {
        int baseMoveRange = Mathf.Max(0, playerData != null ? playerData.moveRange : fallbackMoveRange);
        return baseMoveRange + Mathf.Max(0, moveRangeLevel);
    }

    [Serializable]
    private struct UpgradeRule
    {
        [Min(1)]
        public int costBeads;

        [Range(0, 100)]
        public int successPercent;
        public UpgradeRule(int costBeads, int successPercent)
        {
            this.costBeads = costBeads;
            this.successPercent = successPercent;
        }
    }

    // 배열 인덱스는 현재 강화 단계
    // Element 0은 0강 → 1강, Element 1은 1강 → 2강에 사용하는 규칙
    // 1번째는 소모 재화 2번째는 성공확률
    [Header("무기 강화")]
    [SerializeField]
    private UpgradeRule[] swordRules =
    {
        new UpgradeRule(20, 100),
        new UpgradeRule(35, 80),
        new UpgradeRule(50, 60),
        new UpgradeRule(80, 40)
    };
    [SerializeField]
    private UpgradeRule[] spearRules =
    {
        new UpgradeRule(20, 100),
        new UpgradeRule(35, 80),
        new UpgradeRule(50, 60)
    };
    [SerializeField]
    private UpgradeRule[] gunRules =
    {
        new UpgradeRule(20, 100),
        new UpgradeRule(35, 80)
    };

    [SerializeField]
    private UpgradeRule[] magicRules =
    {
        new UpgradeRule(20, 100)
    };

    [Header("플레이어 스탯 강화")]
    [SerializeField]
    private UpgradeRule[] healthRules =
    {
        new UpgradeRule(20, 100),
        new UpgradeRule(35, 80),
        new UpgradeRule(50, 60)
    };

    [SerializeField]
    private UpgradeRule[] moveRangeRules =
    {
        new UpgradeRule(30, 100)
    };
    // 다음 단계의 해금 조건과 비용을 검사하고, 저장 성공 여부까지 결과로 돌려준다.
    public UpgradeResult TryUpgrade(UpgradeType type)
    {
        UpgradeRule[] rules = GetRules(type);
        if (rules == null || rules.Length == 0)
            return UpgradeResult.InvalidRule;

        try
        {
            // 현재 단계에 해당하는 강화 규칙을 확인
            int level = GameSession.GetUpgradeLevel(type);
            if (level >= rules.Length)
                return UpgradeResult.MaxLevel;

            if (level >= GameSession.GetUnlockedUpgradeLevel(type))
                return UpgradeResult.Locked;

            UpgradeRule rule = rules[level];

            if (!IsValidRule(rule))
            {
                return UpgradeResult.InvalidRule;
            }

            int balance = GameSession.Beads;
            if (balance < rule.costBeads)
                return UpgradeResult.NotEnoughBeads;

            // 0~99 까지
            bool succeeded = UnityEngine.Random.Range(0, 100) < rule.successPercent;
            int nextLevel = succeeded ? level + 1 : level;

            // 성공과 실패 모두 비용을 지불 성공한다면 단계 증가
            GameSession.SaveUpgradeResult(type, balance - rule.costBeads, nextLevel);

            return succeeded ? UpgradeResult.Success : UpgradeResult.Failed;
        }
        catch (Exception exception) when (
            exception is IOException ||
            exception is UnauthorizedAccessException ||
            exception is ArgumentException)
        {
            Debug.LogException(exception, this);
            return UpgradeResult.SaveFailed;
        }
    }

    public bool TryGetUpgradeInfo(UpgradeType type, int level, out int cost, out int successPercent)
    {
        cost = 0;
        successPercent = 0;
        UpgradeRule[] rules = GetRules(type);
        if (rules == null || level < 0 || level >= rules.Length)
            return false;

        UpgradeRule rule = rules[level];
        if (!IsValidRule(rule))
            return false;

        cost = rule.costBeads;
        successPercent = rule.successPercent;
        return true;
    }

    private static bool IsValidRule(UpgradeRule rule) =>
        rule.costBeads > 0 && rule.successPercent >= 0 && rule.successPercent <= 100;

    public int GetMaxLevel(UpgradeType type) => GetRules(type)?.Length ?? 0;

    // ===== 테스트 창 '밸런스'에서 바꾼 강화 규칙 (이번 플레이 동안만) =====
    // 키 "Sword_0" = 칼 0강 → 1강, 값 x = 비용, y = 성공 확률
    public static Dictionary<string, Vector2Int> TestRules = new Dictionary<string, Vector2Int>();

    public int RuleCount(UpgradeType type)
    {
        UpgradeRule[] rules = GetRules(type);
        return rules == null ? 0 : rules.Length;
    }

    public Vector2Int Rule(UpgradeType type, int level) // (비용, 확률)
    {
        UpgradeRule[] rules = GetRules(type);

        if (rules == null || level < 0 || level >= rules.Length)
            return Vector2Int.zero;

        return new Vector2Int(rules[level].costBeads, rules[level].successPercent);
    }

    private UpgradeRule[] GetRules(UpgradeType type)
    {
        UpgradeRule[] rules = GetBaseRules(type);

        if (rules == null || TestRules.Count == 0)
            return rules;

        // 테스트 값이 있으면 복사본에 덮어써서 돌려줌 (원래 배열은 그대로)
        UpgradeRule[] copy = (UpgradeRule[])rules.Clone();

        for (int i = 0; i < copy.Length; i++)
        {
            Vector2Int rule;

            if (TestRules.TryGetValue(type + "_" + i, out rule))
                copy[i] = new UpgradeRule(rule.x, rule.y);
        }

        return copy;
    }

    private UpgradeRule[] GetBaseRules(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.Sword: return swordRules;
            case UpgradeType.Spear: return spearRules;
            case UpgradeType.Gun: return gunRules;
            case UpgradeType.Magic: return magicRules;
            case UpgradeType.Health: return healthRules;
            case UpgradeType.MoveRange: return moveRangeRules;
            default: return null;
        }
    }
}
