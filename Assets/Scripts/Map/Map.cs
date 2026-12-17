// GoToSTG에서 선택한 맵을 받아 전투판을 만든다. Battle과 EnemyAi가 이곳의 좌표와 이동 가능 여부를 조회한다.

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

[DefaultExecutionOrder(-100)]
public class Map : MonoBehaviour
{
    [SerializeField] private MapData mapDataAsset;

    [Header("맵 이미지")]
    [SerializeField] private Image settingsVisual;
    [SerializeField] private Image settingsVisualSecond;
    [SerializeField] private SpriteRenderer noteRenderer;
    [SerializeField] private Image enemyInfoImage;
    [SerializeField] private Image enemyInfoFoldedImage;
    [SerializeField] private Image enemyInfoSpreadImage;
    [SerializeField] private TMP_Text enemyNameText;

    [SerializeField] BattlePreview battlePreview;

    private TileData[,] mapData;
    // 타일의 월드 좌표가 정해지는 시점을 BattleObjects에 알린다.
    public event System.Action TilesCreated;

    public GameObject MapSize;
    public GameObject TilePrefab;

    public float TileWidthSize;
    public float TileHeightSize;

    public float MapStartX;
    public float MapStartY;

    private int playerTileX = -1;
    private int playerTileY = -1;
    private int enemyTileX = -1;
    private int enemyTileY = -1;
    private bool hasPlayerTile;
    private bool hasEnemyTile;
    private bool playerTileOriginalCanEnemyGo;

    public int PlayerTileX => playerTileX;
    public int PlayerTileY => playerTileY;
    public int EnemyTileX => enemyTileX;
    public int EnemyTileY => enemyTileY;
    public bool HasPlayerTile => hasPlayerTile;
    public bool HasEnemyTile => hasEnemyTile;


    // 타일 콜라이더로 해당 타일의 데이터를 찾음
    private Dictionary<Collider2D, TileData> tileDataByCollider =
        new Dictionary<Collider2D, TileData>();

    public Color CheckerColor = new Color(0.25f, 0.25f, 0.3f, 0.07f);
    public Color FrameColor = new Color(0.2f, 0.2f, 0.25f, 0.9f);
    public float FrameThickness = 0.08f;

    public int Width => mapDataAsset.width;
    private CharacterData phaseEnemyData;
    public CharacterData EnemyData => phaseEnemyData != null ? phaseEnemyData : mapDataAsset?.EnemyData;

    // 적이 쓰러지면 Battle.GoClear가 호출한다. 다음 적이 있으면 해당 페이즈로 넘어간다.
    public bool TryAdvanceEnemyPhase()
    {
        if (phaseEnemyData != null || mapDataAsset == null || mapDataAsset.SecondPhaseEnemy == null)
            return false;

        phaseEnemyData = mapDataAsset.SecondPhaseEnemy;
        UpdateEnemyName();
        return true;
    }
    public Color EnemyColor => mapDataAsset.enemyColor; // 스테이지별 적 공격·이동 칸 색
    public Color EnemyHpColor => mapDataAsset.enemyHpColor; // 스테이지별 적 HP 꽃잎 색
    public string MapName => mapDataAsset.name; // Stg1 ~ Stg4 (스테이지별 소리 고를 때)
    public List<MapObjectPlacement> Placements => mapDataAsset.objectPlacements; // 오브젝트 배치 (BattleObjects)
    public int Height => mapDataAsset.height;
    public string[] ClearUnlocks => mapDataAsset.Unlock;
    public ClearData StageClearData => mapDataAsset != null ? mapDataAsset.ClearData : null;

    private void ApplyMapPresentation()
    {
        ApplyImage(settingsVisual, mapDataAsset.Settings1);
        ApplyImage(settingsVisualSecond, mapDataAsset.Settings2);
        ApplyImage(enemyInfoImage, mapDataAsset.EnemyInfo);
        ApplyImage(enemyInfoFoldedImage, mapDataAsset.EnemyInfoFolded);
        ApplyImage(enemyInfoSpreadImage, mapDataAsset.EnemyInfoSpread);

        if (noteRenderer != null && mapDataAsset.Note != null)
            noteRenderer.sprite = mapDataAsset.Note;

        UpdateEnemyName();
    }

    private void UpdateEnemyName()
    {
        string displayName = EnemyData?.displayName;
        if (enemyNameText != null && !string.IsNullOrWhiteSpace(displayName))
            enemyNameText.text = displayName;
    }

    private static void ApplyImage(Image image, Sprite sprite)
    {
        if (image != null && sprite != null)
            image.sprite = sprite;
    }

    // 선택한 맵 데이터를 읽고 플레이어와 적의 시작 칸을 정한다.
    private void Awake()
    {
        MapData selectedMap = GoToSTG.TakePendingMap();
        if (selectedMap != null)
            mapDataAsset = selectedMap;

        if (mapDataAsset != null)
            ApplyMapPresentation();

        if (mapDataAsset == null || MapSize == null)
        {
            Debug.LogError("MapData 또는 MapSize가 지정되지 않았습니다.");
            enabled = false;
            return;
        }

        int width = mapDataAsset.width;
        int height = mapDataAsset.height;

        if (width <= 0 || height <= 0)
        {
            Debug.LogError("맵의 가로와 세로 크기는 1 이상이어야 합니다.");
            enabled = false;
            return;
        }

        TileWidthSize = MapSize.transform.localScale.x / width;
        TileHeightSize = MapSize.transform.localScale.y / height;

        MapStartX =
            MapSize.transform.position.x - MapSize.transform.localScale.x / 2f;

        MapStartY =
            MapSize.transform.position.y - MapSize.transform.localScale.y / 2f;

        mapData = new TileData[width, height];

        // MapData 에셋의 타일 데이터를 런타임 배열로 복사
        if (mapDataAsset.tiles != null)
        {
            foreach (TileData source in mapDataAsset.tiles)
            {
                if (source == null)
                    continue;

                if (source.x < 0 || source.x >= width ||
                    source.y < 0 || source.y >= height)
                {
                    Debug.LogWarning(
                        $"잘못된 타일 좌표입니다: ({source.x}, {source.y})"
                    );
                    continue;
                }

                mapData[source.x, source.y] = new TileData
                {
                    x = source.x,
                    y = source.y,

                    // 플레이어 시작 위치는 아래에서 무작위로 지정
                    OnPlayer = false,
                    Visitable = source.Visitable,
                    CanEnemyGo = source.CanEnemyGo,
                    CanPlayerGo = source.CanPlayerGo,
                    OnEnemy = false
                };
            }
        }

        // 플레이어가 배치될 타일의 x, y를 무작위로 선택
        if (TryChooseStartTile(forEnemy: false, out TileData playerStart))
            SetPlayerTile(playerStart.x, playerStart.y);

        if (TryChooseStartTile(forEnemy: true, out TileData enemyStart))
            SetEnemyTile(enemyStart.x, enemyStart.y);
        else
        {
            Debug.LogError("플레이어 혹은 적을 배치할 수 있는 타일이 없습니다.");
        }

        // 맵 크기 지정용 오브젝트를 게임 중 숨김
        SpriteRenderer mapSizeRenderer =
            MapSize.GetComponent<SpriteRenderer>();

        if (mapSizeRenderer != null)
            mapSizeRenderer.enabled = false;
    }

    // 타일을 만든 뒤 배치 준비가 끝났음을 알리고 테두리를 그린다.
    private void Start()
    {
        if (TilePrefab == null)
        {
            Debug.LogError("TilePrefab이 지정되지 않았습니다.");
            return;
        }

        if (battlePreview == null)
            battlePreview = FindFirstObjectByType<BattlePreview>();

        CreateTiles();
        TilesCreated?.Invoke();
        CreateFrame();
    }

    // 배열 순서대로 후보를 모은다. 적만 통행 가능 여부와 플레이어와의 거리까지 검사한다.
    private bool TryChooseStartTile(bool forEnemy, out TileData selected)
    {
        var candidates = new List<TileData>();
        foreach (TileData tile in mapData)
        {
            if (tile == null)
                continue;

            if (forEnemy && (!tile.Visitable || !tile.CanEnemyGo || IsNearPlayer(tile.x, tile.y)))
                continue;

            candidates.Add(tile);
        }

        selected = null;
        if (candidates.Count == 0)
            return false;

        selected = candidates[Random.Range(0, candidates.Count)];
        return true;
    }

    // 플레이어 타일 좌표와 OnPlayer 표시를 함께 갱신
    // 이동 판정에 쓰는 좌표와 점유 표시를 바꾼다. 화면 속 캐릭터의 이동은 Battle에서 처리한다.
    public bool SetPlayerTile(int newX, int newY)
    {
        if (!IsValidTile(newX, newY))
            return false;

        if (hasPlayerTile)
        {
            mapData[playerTileX, playerTileY].OnPlayer = false;
            mapData[playerTileX, playerTileY].CanEnemyGo =
                playerTileOriginalCanEnemyGo;
        }

        playerTileX = newX;
        playerTileY = newY;

        // 플레이어 배치로 덮어쓰기 전의 지형 설정을 저장한다.
        playerTileOriginalCanEnemyGo = mapData[playerTileX, playerTileY].CanEnemyGo;
        mapData[playerTileX, playerTileY].OnPlayer = true;
        hasPlayerTile = true;
        mapData[playerTileX, playerTileY].CanEnemyGo = false;

        return true;
    }
    // 적의 출발 칸과 도착 칸의 점유 상태를 함께 바꾼다. 플레이어의 공격은 갱신된 좌표를 읽는다.
    public bool SetEnemyTile(int newX, int newY)
    {
        if (!IsValidTile(newX, newY)) return false;
        if (hasEnemyTile)
            mapData[enemyTileX, enemyTileY].OnEnemy = false;
        enemyTileX = newX;
        enemyTileY = newY;

        mapData[enemyTileX,enemyTileY].OnEnemy = true;
        hasEnemyTile = true;
        // 적 점유 여부는 OnEnemy로 검사하고 지형의 이동 설정은 유지한다.

        return true;
    }

    public bool IsValidTile(int x, int y) //Valid 유효한
    {
        return mapData != null &&
               x >= 0 && x < Width &&
               y >= 0 && y < Height &&
               mapData[x, y] != null;
    }

    private void CreateTiles()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                if (mapData[x, y] != null)
                    CreateTile(x, y);
            }
        }
    }

    private void CreateTile(int x, int y)
    {
        GameObject tile = Instantiate(TilePrefab);

        SetTileTransform(tile.transform, x, y);
        RegisterTileCoordinate(tile, x, y);
        SetupTileVisuals(tile, x, y);
    }

    // 타일을 배치하면서 월드 좌표를 해당 TileData에 저장
    private void SetTileTransform(Transform tileTransform, int x, int y)
    {
        tileTransform.localScale = new Vector3(
            TileWidthSize,
            TileHeightSize,
            1f 
        );

        Vector3 worldPosition = new Vector3(
            MapStartX + TileWidthSize * (x + 0.5f),
            MapStartY + TileHeightSize * (y + 0.5f),
            1f
        );

        tileTransform.position = worldPosition;
        mapData[x, y].worldPosition = worldPosition;
    }

    private void RegisterTileCoordinate(GameObject tile, int x, int y) //  타일(Tile) 좌표(Coordinate) 등록(Register)
    {
        Collider2D tileCollider = tile.GetComponent<Collider2D>();

        if (tileCollider == null)
        {
            Debug.LogError($"타일 ({x}, {y})에 Collider2D가 없습니다.");
            return;
        }

        tileDataByCollider[tileCollider] = mapData[x, y];
    }

    private Sprite[] tileSprites; // 손그림 테두리 여러 장 (Resources/TileSprites), 칸마다 랜덤

    private void SetupTileVisuals(GameObject tile, int x, int y)
    {
        if (tileSprites == null)
        {
            tileSprites = Resources.LoadAll<Sprite>("TileSprites");
        }

        SpriteRenderer line = tile.GetComponent<SpriteRenderer>();

        if (line != null && tileSprites.Length > 0)
        {
            line.sprite = tileSprites[Random.Range(0, tileSprites.Length)];
        }

        SpriteRenderer fill =
            tile.transform.Find("Fill").GetComponent<SpriteRenderer>();

        fill.color = (x + y) % 2 == 0
            ? CheckerColor
            : Color.clear;

        if (battlePreview != null)
            battlePreview.AddTile(x, y, fill);
    }

    // 콜라이더에 해당하는 타일의 x, y를 반환
    public bool TryGetTileCoordinate(
        Collider2D tileCollider,
        out int x,
        out int y)
    {
        x = -1;
        y = -1;

        if (!tileDataByCollider.TryGetValue(tileCollider, out TileData tile))
            return false;

        x = tile.x;
        y = tile.y;
        return true;
    }

    // 저장된 타일 월드 좌표를 가져옴
    public bool TryGetTileWorldPosition(
        int x,
        int y,
        out Vector3 worldPosition)
    {
        worldPosition = Vector3.zero;

        if (!IsValidTile(x, y))
            return false;

        worldPosition = mapData[x, y].worldPosition;
        return true;
    }

    // 플레이어 타일의 월드 좌표를 가져옴
    public bool TryGetPlayerWorldPosition(out Vector3 worldPosition)
    {
        return TryGetTileWorldPosition(
            playerTileX,
            playerTileY,
            out worldPosition
        );
    }
    public bool TryGetEnemyWorldPosition(out Vector3 worldPosition)
    {
        return TryGetTileWorldPosition(
            enemyTileX,
            enemyTileY,
            out worldPosition
        );
    }
    

    private void CreateFrame()
    {
        SpriteRenderer fill =
            TilePrefab.transform.Find("Fill").GetComponent<SpriteRenderer>();

        float width = MapSize.transform.localScale.x;
        float height = MapSize.transform.localScale.y;

        float centerX = MapStartX + width / 2f;
        float centerY = MapStartY + height / 2f;

        CreateFrameLine(
            fill,
            new Vector2(centerX, MapStartY),
            new Vector2(width + FrameThickness, FrameThickness)
        );

        CreateFrameLine(
            fill,
            new Vector2(centerX, MapStartY + height),
            new Vector2(width + FrameThickness, FrameThickness)
        );

        CreateFrameLine(
            fill,
            new Vector2(MapStartX, centerY),
            new Vector2(FrameThickness, height)
        );

        CreateFrameLine(
            fill,
            new Vector2(MapStartX + width, centerY),
            new Vector2(FrameThickness, height)
        );
    }

    private void CreateFrameLine(
        SpriteRenderer fill,
        Vector2 position,
        Vector2 size)
    {
        GameObject line = new GameObject("BoardFrame");

        line.transform.position =
            new Vector3(position.x, position.y, 1f);

        SpriteRenderer renderer = line.AddComponent<SpriteRenderer>();
        renderer.color = FrameColor;
        renderer.sortingOrder = 2;

        // 손그림 선 (Resources/BoardFrame/frame_line.png, 가로로 긴 삐뚤한 선)
        Sprite wobblyLine = Resources.Load<Sprite>("BoardFrame/frame_line");

        if (wobblyLine == null) // 없으면 원래처럼 네모 막대
        {
            renderer.sprite = fill.sprite;
            renderer.sharedMaterial = fill.sharedMaterial;
            line.transform.localScale = new Vector3(size.x, size.y, 1f);
            return;
        }

        renderer.sprite = wobblyLine;
        renderer.flipX = Random.Range(0, 2) == 0; // 네 변이 똑같아 보이지 않게

        float length = size.x;
        float thickness = size.y;

        if (size.y > size.x) // 세로 변은 눕힌 그림을 90도 세움
        {
            length = size.y;
            thickness = size.x;
            line.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        }

        // 그림 높이 안에 선이 1/3쯤이라 두께는 3배
        float spriteWidth = wobblyLine.bounds.size.x;
        float spriteHeight = wobblyLine.bounds.size.y;
        line.transform.localScale = new Vector3(length / spriteWidth, thickness * 3f / spriteHeight, 1f);
    }

    private bool IsNearPlayer(int x, int y)
    {
        if (Width < 4 || Height < 4)
        {
            Debug.LogError("너비, 높이 4 미만.무조건 옆에 있을 것");
        }
        if (x == -1 || x == -1)
        {
            Debug.LogError("아직 플레이어 타일 정해지지 않음");
        }
        for (int i = x - 1; i <= x + 1; i++)
        {
            for (int j = y - 1; j <= y + 1; j++)
            {
                if (!IsValidTile(i, j))
                    continue;
                if (mapData[i, j].OnPlayer)
                    return true;
            }
        }
        return false;
    }
    public void SetEnemyPassable(TileData tile, bool passable)
    {
        tile.CanEnemyGo = !tile.OnPlayer && passable;
        if (tile.OnPlayer)
            playerTileOriginalCanEnemyGo = passable;
    }

    public bool TryGetTile(int x, int y, out TileData tile)
    {
        tile = null;

        if (mapData == null ||
            x < 0 || x >= mapData.GetLength(0) ||
            y < 0 || y >= mapData.GetLength(1))
        {
            return false;
        }

        tile = mapData[x, y];
        return tile != null;
    }
}
