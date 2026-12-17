// Battle이 적의 전투 상태를 만들 때 사용하는 CharacterStats의 하위 클래스다.

using UnityEngine;

public sealed class EnemyStats : CharacterStats
{
    // 적마다 객체를 하나씩 만들어 현재 HP를 따로 관리
    public EnemyStats(int startingHp, int maxHp, int moveRange)
        : base(startingHp, maxHp, moveRange)
    {
    }
}
