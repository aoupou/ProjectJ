// Battle이 플레이어의 전투 상태를 만들 때 사용하는 CharacterStats의 하위 클래스다.

using UnityEngine;

public sealed class PlayerStats : CharacterStats
{
    // Battle에서 이번 전투에 적용할 체력과 이동력을 넘겨줌
    public PlayerStats(int startingHp, int maxHp, int moveRange)
        : base(startingHp, maxHp, moveRange)
    {
    }
}
