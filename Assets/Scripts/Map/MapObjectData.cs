// BattleObjects가 배치하고 발동시키는 오브젝트의 종류별 설정이다. 피해량이나 지속 시간은 이 에셋에서 조정한다.

using System;
using System.Collections.Generic;
using UnityEngine;

public enum MapObjectType
{
    Apple, SupplyStation, Thumbtack, StickyGlue, Wormhole, PowderBarrel, PlasmaLaser, PostIt
}

public enum SupplyRewardType
{
    Heal, IncreaseMaxHp, IncreaseAttack, IncreaseMoveRange, GiveItem
}

[Serializable]
public struct SupplyReward
{
    public SupplyRewardType type;
    [Min(0)] public int amount;
    public string itemId;
}

[CreateAssetMenu(fileName = "MapObjectData", menuName = "Game/Map Object Data")]
public sealed class MapObjectData : ScriptableObject
{
    public MapObjectType objectType;
    public Sprite sprite;

    [Header("보급 스테이션")]
    public List<SupplyReward> supplyRewards = new();

    [Header("사과")]
    [Min(0)] public int healAmount = 1;

    [Header("압정")]
    [Min(1)] public int immobilizeTurns = 1;

    [Header("끈적이")]
    [Min(0)] public int moveRangePenalty = 1;
    [Min(1)] public int stickyLifetimeTurns = 2;

    [Header("화약통")]
    [Min(0)] public int explosionRadius = 1;
    [Min(0)] public int explosionDamage;

    [Header("플라즈마 레이저")]
    public bool laserStartsOn;
    [Min(0)] public int laserContactDamage;
}
