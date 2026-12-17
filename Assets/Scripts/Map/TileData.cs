// Map이 관리하는 한 칸의 좌표와 점유 상태다. BattlePreview와 EnemyAi가 이동 후보를 검사할 때 읽는다.

using UnityEngine;

[System.Serializable]
public class TileData
{
    public int x;
    public int y;

    public bool OnPlayer = false;
    public bool OnEnemy =false;

    public bool CanEnemyGo = true; 
    public bool CanPlayerGo = true;
    public bool Visitable = true; 
    // 현재 실행 중인 맵에서 사용하며 MapData 에셋에는 저장하지 않음
    [System.NonSerialized]
    public Vector3 worldPosition;
}