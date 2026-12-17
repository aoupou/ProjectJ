// 사과의 배치, 그림 생성, 수집을 맡는다. Map은 타일을 만든 후 초기 배치를 요청하고 Battle은 Map을 통해 사과를 수집한다.

using System.Collections.Generic;
using UnityEngine;

internal sealed class MapApples
{
    private readonly Map map;
    private readonly TileData[,] mapData;
    private readonly Sprite appleSprite;
    private Sprite temporaryAppleSprite;
    private readonly List<TileData> candidates = new List<TileData>();

    public MapApples(Map map, TileData[,] mapData, Sprite appleSprite)
    {
        this.map = map;
        this.mapData = mapData;
        this.appleSprite = appleSprite;
    }

    private readonly List<(Vector2Int Tile, GameObject View, int Heal)> apples = new();

    public bool HasApple(Vector2Int tile) => apples.Exists(apple => apple.Tile == tile);

    public bool TryCollectApple(Vector2Int tile, out int healAmount)
    {
        healAmount = 0;
        int index = apples.FindIndex(apple => apple.Tile == tile);
        if (index < 0)
            return false;

        var apple = apples[index];
        apples.RemoveAt(index);
        Object.Destroy(apple.View);
        healAmount = apple.Heal;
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
            !HasApple(new Vector2Int(tile.x, tile.y));
    }

    private void SpawnRandomApple(MapObjectData data)
    {
        candidates.Clear();
        foreach (TileData tile in mapData)
        {
            if (CanPlaceApple(tile))
                candidates.Add(tile);
        }

        if (candidates.Count > 0)
            PlaceApple(candidates[Random.Range(0, candidates.Count)], data);
    }

    // 먼저 고정 사과를 놓고 남은 자리에서만 무작위 위치를 뽑는다.
    public void PlaceInitialApples()
    {
        foreach (MapObjectPlacement placement in map.Placements)
        {
            if (placement?.objectData == null ||
                placement.objectData.objectType != MapObjectType.Apple ||
                placement.mode != MapObjectPlacementMode.Fixed)
                continue;

            if (map.TryGetTile(placement.position.x, placement.position.y, out TileData tile) &&
                CanPlaceApple(tile))
                PlaceApple(tile, placement.objectData);
        }

        foreach (MapObjectPlacement placement in map.Placements)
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
        float scale = BattleObjects.ObjectSize * Mathf.Min(map.TileWidthSize / size.x, map.TileHeightSize / size.y); // 칸의 0.9배
        view.transform.position = tile.worldPosition;
        view.transform.localScale = new Vector3(scale, scale, 1f);
        view.transform.SetParent(map.transform, worldPositionStays: true);
        int heal = data != null ? Mathf.Max(0, data.healAmount) : 1;
        apples.Add((new Vector2Int(tile.x, tile.y), view, heal));
    }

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

    public void ReleaseTemporarySprite()
    {
        // Inspector에 넣은 에셋은 공유 리소스이므로 임시 그림만 정리한다.
        if (temporaryAppleSprite == null)
            return;

        Object.Destroy(temporaryAppleSprite.texture);
        Object.Destroy(temporaryAppleSprite);
    }
}
