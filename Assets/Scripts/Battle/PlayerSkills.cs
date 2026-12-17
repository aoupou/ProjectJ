// Battle이 공격할 때 무기 효과를 읽고, 전투 중 쌓이는 마법 스택과 독의 남은 턴을 관리한다.

using UnityEngine;

public sealed class PlayerSkills
{
    public const int RequiredMagicStacks = 5;
    public int MagicStacks { get; private set; }

    public void TestFillMagicStacks() => MagicStacks = RequiredMagicStacks; // 테스트 버튼용

    public const int MaxSushi = 2; // 청새치 초밥 최대 중첩 (강화 기획서)
    private int sushiCount;        // 이번 전투에서 먹은 초밥 수
    private int poisonDamage;
    private int poisonTurns;
    private bool poisonApplied;
    public int PoisonTurns => poisonTurns;
    public int PoisonDamage => poisonDamage;

    public static bool TestAlwaysFollowUp; // 테스트 버튼용: 검 공격이 맞으면 무조건 추가공격

    public bool TryFollowUp(WeaponData weapon) // 검 추가공격 (청새치) 확률
    {
        if (TestAlwaysFollowUp && weapon.weaponType == WeaponType.Sword)
            return true;

        return Roll(ReadEffect(weapon, WeaponEffectType.FollowUpChance));
    }

    public int TryEatSushi(WeaponData weapon) // 추가공격 성공 후 청새치 초밥: 늘어날 최대 HP (못 먹으면 0)
    {
        int maxHpUp = ReadEffect(weapon, WeaponEffectType.SushiDamage); // 이름은 SushiDamage지만 값 = 최대 HP 증가량

        if (maxHpUp <= 0 || sushiCount >= MaxSushi)
            return 0;

        sushiCount++;
        return maxHpUp;
    }

    public bool ShouldSpawnApple(WeaponData weapon) =>
        Roll(ReadEffect(weapon, WeaponEffectType.AppleChance));

    public bool ShouldAdvance(WeaponData weapon) =>
        ReadEffect(weapon, WeaponEffectType.Advance) > 0;

    public void ApplyPoison(WeaponData weapon)
    {
        int damage = ReadEffect(weapon, WeaponEffectType.Poison);
        int turns = ReadEffect(weapon, WeaponEffectType.PoisonTurns);
        if (damage <= 0 || turns <= 0)
            return;

        poisonDamage = damage;
        poisonTurns = turns;
        poisonApplied = true;
    }

    public void ClearPoison()
    {
        poisonDamage = 0;
        poisonTurns = 0;
        poisonApplied = false;
    }

    // 턴 종료 때 남은 시간을 갱신한다. 반환한 피해량은 Battle이 적 HP에 적용한다.
    public int TickPoison()
    {
        // 독을 건 바로 그 턴에는 피해와 남은 턴 수를 모두 유지한다. 첫 피해는 다음 턴 종료부터다.
        if (poisonApplied)
        {
            poisonApplied = false;
            return 0;
        }

        if (poisonTurns <= 0)
            return 0;

        poisonTurns--;
        return poisonDamage;
    }

    public void RecordAttack(WeaponData weapon, WeaponData magic)
    {
        if (weapon.weaponType == WeaponType.Magic)
        {
            MagicStacks = 0;
            return;
        }

        int stacks = ReadEffect(magic, WeaponEffectType.MagicStack);
        MagicStacks += Mathf.Min(RequiredMagicStacks - MagicStacks, stacks);
    }

    private static bool Roll(int chance) =>
        chance > 0 && Random.Range(0, 100) < chance;

    private static int ReadEffect(WeaponData weapon, WeaponEffectType type)
    {
        if (weapon == null || weapon.weaponEffects == null)
            return 0;

        foreach (WeaponEffect effect in weapon.weaponEffects)
        {
            if (effect.effectType == type)
                return Mathf.Max(0, effect.value);
        }

        return 0;
    }
}
