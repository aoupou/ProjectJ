using UnityEngine;
using System;

public abstract class CharacterStats
{
    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public int MoveRange { get; }


    public bool IsDead => CurrentHp == 0;

    protected CharacterStats(int startingHp, int maxHp, int moveRange)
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
    public void TakeDamage(int damage)
    {
        if (damage < 0)
            throw new ArgumentOutOfRangeException(nameof(damage));

        // 남은 HP까지만
        CurrentHp -= Math.Min(damage, CurrentHp);
    }
    /// <summary>
    /// 체력 추가 세팅  함수 
    /// </summary>
    /// <param name="amount"></param> item.value
    /// <exception cref="ArgumentOutOfRangeException"></exception>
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
    }
    /// <summary>
    /// 명중률 값 추가 함수 
    /// </summary>
    /// <param name="value">item.value</param>
    /// <param name="turns">item.duration</param> 
    public void AddAcc(int value, int duration)
    {
        
    }
    /// <summary>
    /// 무적 상태로 변환 시켜주는 함수 
    /// </summary>
    /// <param name="value"></param>
    /// <param name="duration"></param>
    public void SetInvincibility (int duration)
    {

    }
}
