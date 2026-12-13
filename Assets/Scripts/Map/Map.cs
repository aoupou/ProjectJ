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
    [SerializeField] private Sprite appleSprite;
    private Sprite temporaryAppleSprite;

    private readonly MapObjects mapObjects = new();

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
    private readonly Dictionary<Vector2Int, (bool player, bool enemy)> collapsedTiles =
        new Dictionary<Vector2Int, (bool player, bool enemy)>();
    public bool HasCollapsedTile => collapsedTiles.Count > 0; // 무너진 칸이 하나라도 있는지 (포스트잇용)

    public int PlayerTileX => playerTileX;
    public int PlayerTileY => playerTileY;
    public int EnemyTileX => enemyTileX;
    public int EnemyTileY => enemyTileY;
    public bool HasPlayerTile => hasPlayerTile;
    public bool HasEnemyTile => hasEnemyTile;

    private BattlePreview tileColor;

    // 타일 콜라이더로 해당 타일의 데이터를 찾음
    private Dictionary<Collider2D, TileData> tileDataByCollider =
        new Dictionary<Collider2D, TileData>();

    public Color CheckerColor = new Color(0.25f, 0.25f, 0.3f, 0.07f);
    public Color FrameColor = new Color(0.2f, 0.2f, 0.25f, 0.9f);
    public float FrameThickness = 0.08f;

    public int Width => mapDataAsset.width;
    private CharacterData phaseEnemyData;
    public CharacterData EnemyData => phaseEnemyData != null ? phaseEnemyData : mapDataAsset?.EnemyData;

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
    public bool HasApple(int x, int y) => mapObjects.HasApple(new Vector2Int(x, y)); // 오브젝트 툴팁용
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
        if (TryGetRandomPlayerTile(out int startX, out int startY))
        {
            SetPlayerTile(startX, startY);
        }
        if(TryGetRandomEnemyTile(out int Ex, out int Ey))
        {
            SetEnemyTile(Ex, Ey);
        }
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

    private void Start()
    {
        if (TilePrefab == null)
        {
            Debug.LogError("TilePrefab이 지정되지 않았습니다.");
            return;
        }

        tileColor = FindObjectOfType<BattlePreview>();

        CreateTiles();
        if (mapDataAsset.objectPlacements != null)
            PlaceInitialApples();
        CreateFrame();
    }

    // 실제 배열에 존재하는 타일 중 하나를 무작위로 선택
    private bool TryGetRandomPlayerTile(out int x, out int y)
    {
        x = -1;
        y = -1;

        List<TileData> availableTiles = new List<TileData>();

        for (int tileX = 0; tileX < Width; tileX++)
        {
            for (int tileY = 0; tileY < Height; tileY++)
            {
                if (mapData[tileX, tileY] != null)
                    availableTiles.Add(mapData[tileX, tileY]);
            }
        }

        if (availableTiles.Count == 0)
            return false;

        TileData selectedTile =
            availableTiles[Random.Range(0, availableTiles.Count)];

        x = selectedTile.x;
        y = selectedTile.y;
        return true; 
    }
    private bool TryGetRandomEnemyTile(out int x, out int y)
    {
        x = -1;
        y = -1;

        List<TileData> availableTiles = new List<TileData>();

        for (int tileX = 0; tileX < Width; tileX++)
        {
            for (int tileY = 0; tileY < Height; tileY++)
            {
                if (mapData[tileX, tileY] != null &&
                    mapData[tileX, tileY].Visitable &&
                    mapData[tileX, tileY].CanEnemyGo &&
                    !IsNearPlayer(tileX, tileY))
                    availableTiles.Add(mapData[tileX, tileY]);
            }
        }

        if (availableTiles.Count == 0)
            return false;

        TileData selectedTile =
            availableTiles[Random.Range(0, availableTiles.Count)];

        x = selectedTile.x;
        y = selectedTile.y;
        return true; 
    }

    // 플레이어 타일 좌표와 OnPlayer 표시를 함께 갱신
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

        TMP_Text damageText =
            tile.transform.Find("DamageText").GetComponent<TMP_Text>();

        fill.color = (x + y) % 2 == 0
            ? CheckerColor
            : Color.clear;

        if (tileColor != null)
            tileColor.AddTile(x, y, fill, damageText);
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
    public void SetVisitableFalse(int x, int y) // 비짓터블 코드 끄면은 캔 플레이어,에너미 고 같이 꺼지도록 헀습니다. 그래도 혹시 모르니, 다른 코드에서는 비짓터블 예외처리 넣어주세요.
    {
        if (!IsValidTile(x, y))
            return;

        TileData tile = mapData[x, y];
        if (tile.Visitable)
        {
            bool canEnemyGo = tile.OnPlayer ? playerTileOriginalCanEnemyGo : tile.CanEnemyGo;
            collapsedTiles[new Vector2Int(x, y)] = (tile.CanPlayerGo, canEnemyGo);
        }

        mapData[x,y].Visitable = false;
        mapData[x,y].CanPlayerGo = false;
        mapData[x,y].CanEnemyGo = false;

        // 플레이어가 이동불가 상태를 바꾸지 못하도록 함
        if (hasPlayerTile && playerTileX == x && playerTileY == y)
            playerTileOriginalCanEnemyGo = false;
    }
    public bool TryRestoreTile(int x, int y)
    {
        var position = new Vector2Int(x, y);
        if (!TryGetTile(x, y, out TileData tile) ||
            !collapsedTiles.TryGetValue(position, out var original))
            return false;

        collapsedTiles.Remove(position);
        tile.Visitable = true;
        tile.CanPlayerGo = original.player;
        tile.CanEnemyGo = !tile.OnPlayer && original.enemy;
        if (tile.OnPlayer)
            playerTileOriginalCanEnemyGo = original.enemy;
        return true;
    }

    public void SpawnApple()
    {
        SpawnRandomApple(Resources.Load<MapObjectData>("MapObjects/Apple"));
    }

    private bool CanPlaceApple(TileData tile)
    {
        return tile != null && tile.Visitable && tile.CanPlayerGo &&
            !tile.OnPlayer && !tile.OnEnemy &&
            !mapObjects.HasApple(new Vector2Int(tile.x, tile.y));
    }

    private void SpawnRandomApple(MapObjectData data)
    {
        var candidates = new List<TileData>();
        foreach (TileData tile in mapData)
        {
            if (CanPlaceApple(tile))
                candidates.Add(tile);
        }

        if (candidates.Count > 0)
            PlaceApple(candidates[Random.Range(0, candidates.Count)], data);
    }

    private void PlaceInitialApples()
    {
        foreach (MapObjectPlacement placement in mapDataAsset.objectPlacements)
        {
            if (placement?.objectData == null ||
                placement.objectData.objectType != MapObjectType.Apple ||
                placement.mode != MapObjectPlacementMode.Fixed)
                continue;

            if (TryGetTile(placement.position.x, placement.position.y, out TileData tile) &&
                CanPlaceApple(tile))
                PlaceApple(tile, placement.objectData);
        }

        foreach (MapObjectPlacement placement in mapDataAsset.objectPlacements)
        {
            if (placement?.objectData == null ||
                placement.objectData.objectType != MapObjectType.Apple ||
                placement.mode != MapObjectPlacementMode.Random)
                continue;

            for (int i = 0; i < Mathf.Min(placement.randomCount, mapData.Length); i++)
                SpawnRandomApple(placement.objectData);
        }
    }

    private void PlaceApple(TileData tile, MapObjectData data)
    {
        Sprite sprite = data != null && data.sprite != null ? data.sprite : appleSprite;
        if (sprite == null)
        {
            if (temporaryAppleSprite == null)
                temporaryAppleSprite = CreateAppleSprite();
            sprite = temporaryAppleSprite;
        }

        var view = new GameObject("Apple");
        var renderer = view.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 5;
        Vector3 size = sprite.bounds.size;
        float scale = BattleObjects.ObjectSize * Mathf.Min(TileWidthSize / size.x, TileHeightSize / size.y); // 칸의 0.9배
        view.transform.position = tile.worldPosition;
        view.transform.localScale = new Vector3(scale, scale, 1f);
        view.transform.SetParent(transform, worldPositionStays: true);
        mapObjects.AddApple(new Vector2Int(tile.x, tile.y), view, data != null ? data.healAmount : 1);
    }

    public bool TryCollectApple(int x, int y, out int healAmount) =>
        mapObjects.TryCollectApple(new Vector2Int(x, y), out healAmount);

    private static Sprite CreateAppleSprite()
    {
        const int size = 16;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 pixel = new Vector2(x, y);
                bool body = Vector2.SqrMagnitude(pixel - new Vector2(6, 6)) <= 25 ||
                            Vector2.SqrMagnitude(pixel - new Vector2(10, 6)) <= 25;
                Color color = body ? new Color32(222, 43, 52, 255) : Color.clear;
                if (x == 8 && y >= 11 && y <= 14)
                    color = new Color32(113, 68, 35, 255);
                if (y >= 13 && x > 8 && x - 9 <= y - 12)
                    color = new Color32(82, 166, 57, 255);

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private void OnDestroy()
    {
        // Inspector에 넣은 에셋은 공유 리소스이므로 임시 그림만 정리한다.
        if (temporaryAppleSprite == null)
            return;

        Destroy(temporaryAppleSprite.texture);
        Destroy(temporaryAppleSprite);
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
