// Map이 읽는 전투판 설정이다. 에디터에서 GenerateTiles로 칸 데이터를 준비한다.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public enum MapObjectPlacementMode { Fixed, Random }

[System.Serializable]
public sealed class MapObjectPlacement
{
    public MapObjectData objectData;
    public MapObjectPlacementMode mode;
    public Vector2Int position;
    [Min(1)] public int randomCount = 1;
    public Vector2Int laserReceiverPosition;
}

[CreateAssetMenu(fileName = "MapData", menuName = "Game/Map Data")]
public class MapData : ScriptableObject

{
    [Header("등장 적")]
    [SerializeField] private CharacterData enemyData;
    public CharacterData EnemyData => enemyData;
    [SerializeField] private CharacterData secondPhaseEnemy;
    public CharacterData SecondPhaseEnemy => secondPhaseEnemy;
    public int width;
    public int height;

    [Header("적 HP 꽃잎 색 (스테이지마다)")]
    public Color enemyHpColor = new Color(0.95f, 0.35f, 0.35f, 1f);

    [Header("적 공격·이동 칸 색 (스테이지마다)")]
    public Color enemyColor = new Color(1f, 0.2f, 0.2f, 0.6f);
    public List<TileData> tiles;

    [Header("전투 시작 시 오브젝트 배치")]
    public List<MapObjectPlacement> objectPlacements = new();

    [Header("클리어 시 해금")]
    public string[] Unlock = System.Array.Empty<string>();
    [SerializeField] private ClearData clearData;
    public ClearData ClearData => clearData;

    [SerializeField] private Sprite settings1;
    [SerializeField] private Sprite settings2;
    [FormerlySerializedAs("enemyInfo1")]
    [SerializeField] private Sprite enemyInfo;
    [SerializeField] private Sprite enemyInfoFolded;
    [SerializeField] private Sprite enemyInfoSpread;
    [SerializeField] private Sprite note;

    public Sprite Settings1 => settings1;
    public Sprite Settings2 => settings2;
    public Sprite EnemyInfo => enemyInfo;
    public Sprite EnemyInfoFolded => enemyInfoFolded;
    public Sprite EnemyInfoSpread => enemyInfoSpread;
    public Sprite Note => note;

    // 설정한 가로·세로 크기에 맞춰 타일 데이터를 생성
    public void GenerateTiles()
    {
        if (tiles == null)
            tiles = new List<TileData>();
        else
            tiles.Clear();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                tiles.Add(new TileData
                {
                    x = x,
                    y = y
                });
            }
        }
    }
}
