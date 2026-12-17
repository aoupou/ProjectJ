// Battle이 피해와 회복을 적용할 때 쓰는 공통 전투 상태다. 플레이어와 적은 각각 별도의 인스턴스를 쓴다. 턴이 끝나면 아이템 효과의 남은 시간을 줄인다.

using UnityEngine;
using System;

public sealed class CharacterStats
{
    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public int MoveRange { get; }


    private int accuracyTurns;
    private int invincibilityTurns;

    public int AccuracyBonus { get; private set; }
    public int AccuracyTurns => accuracyTurns;
    public int InvincibilityTurns => invincibilityTurns;
    public int BattleMaxHpBonus { get; private set; }
    public bool IsInvincible => invincibilityTurns > 0;
    public bool IsDead => CurrentHp == 0;

    public CharacterStats(int startingHp, int maxHp, int moveRange)
    {
        if (maxHp <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxHp));

        if (startingHp < 0 || startingHp > maxHp)
            throw new ArgumentOutOfRangeException(nameof(startingHp));

        if (moveRange < 0)
            throw new ArgumentOutOfRangeException(nameof(moveRange));

        MaxHp = maxHp;
        CurrentHp = startingHp;
        MoveRange = moveRange;
    }
    public void TestSetHp(int hp) // 테스트 창: HP 바로 정하기 (최대 HP까지)
    {
        CurrentHp = Math.Max(0, Math.Min(hp, MaxHp));
    }

    public void TakeDamage(int damage)
    {
        if (damage < 0)
            throw new ArgumentOutOfRangeException(nameof(damage));

        // 남은 HP까지만
        if (!IsInvincible)
            CurrentHp -= Math.Min(damage, CurrentHp);
    }
    // 회복으로 쓰러진 캐릭터를 되살리지는 않는다. 최대 체력까지만 회복한다.
    public void Heal(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        // 예외처리
        if (IsDead)
            return;

        // 최대 Hp이상으로는 X.
        CurrentHp += amount;
        if(CurrentHp >= MaxHp)
            CurrentHp = MaxHp;
    }
    /// <summary>
    /// 최대 체력 + 체력 설정 함수  
    /// </summary>
    /// <param name="amount">item.value </param> 
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public void AddMaxHeal(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        // 예외처리
        if (IsDead)
            return;
        
        CurrentHp += amount;
        MaxHp += amount;
        BattleMaxHpBonus += amount;
    }
    /// <summary>
    /// 명중률 값 추가 함수 
    /// </summary>
    /// <param name="value">item.value</param>
    /// <param name="turns">item.duration</param> 
    public void AddAcc(int value, int duration)
    {
        AccuracyBonus = Mathf.Clamp(value, 0, 100);
        accuracyTurns = Mathf.Max(0, duration);
        if (accuracyTurns == 0)
            AccuracyBonus = 0;
    }
    /// <summary>
    /// 무적 상태로 변환 시켜주는 함수 
    /// </summary>
    /// <param name="value"></param>
    /// <param name="duration"></param>
    public void SetInvincibility(int duration)
    {
        invincibilityTurns = Mathf.Max(invincibilityTurns, duration);
    }

    public void TickItemBuffs()
    {
        if (accuracyTurns > 0 && --accuracyTurns == 0)
            AccuracyBonus = 0;
        if (invincibilityTurns > 0)
            invincibilityTurns--;
    }
}
