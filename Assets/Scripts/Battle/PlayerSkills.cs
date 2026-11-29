using UnityEngine;

public sealed class PlayerSkills
{
    public const int RequiredMagicStacks = 5;
    public int MagicStacks { get; private set; }

    private int sushiBonus;
    private int poisonDamage;
    private int poisonTurns;
    private bool poisonApplied;

    public int ConsumeSushiBonus()
    {
        int bonus = sushiBonus;
        sushiBonus = 0;
        return bonus;
    }

    public bool TryFollowUp(WeaponData weapon)
    {
        if (!Roll(ReadEffect(weapon, WeaponEffectType.FollowUpChance)))
            return false;

        sushiBonus = ReadEffect(weapon, WeaponEffectType.SushiDamage);
        return true;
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

    public int TickPoison()
    {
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
