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

    public void Record(int turns, int remainingHp, int maxHp)
    {
        Turns = turns;
        RemainingHp = remainingHp;
        MaxHp = maxHp;
        HasResult = true;
    }
}
