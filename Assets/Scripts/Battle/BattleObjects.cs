// 판 위 오브젝트 (사과, 장치) 놓기, 발동, 지우기. 이동하면 Battle이 PlayerEnter / EnemyEnter 부름

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//  - 사과: 플레이어가 밟으면 먹고, 그 칸에 다른 장치 있으면 그것도 발동
//  - 보급 스테이션: 플레이어가 올라가면 보상 하나 랜덤 (한 번 쓰면 사라짐)
//  - 압정: 플레이어가 올라가면 immobilizeTurns 턴 동안 이동 못 함
//  - 끈적이: 플레이어가 올라가면 stickyLifetimeTurns 턴 동안 이동력 -moveRangePenalty
//  - 웜홀: 플레이어나 적이 올라가면 빈 칸 아무 데나로 이동
//  - 화약통: 플레이어나 적 공격이 닿으면 터짐 (주변 explosionRadius 칸, explosionDamage 피해, 옆 화약통도 같이)
//  - 플라즈마 레이저: 발신기~수신기 사이 레이저. 켜져 있으면 못 지나가고, 켜질 때 그 줄에 있으면 피해. 공격이 닿으면 켜짐/꺼짐
// 배치는 MapData.objectPlacements (Fixed = position 칸, Random = randomCount 개)
// Battle.Awake에서 붙음
public class BattleObjects : MonoBehaviour
{
    public const float ObjectSize = 0.9f; // 칸 크기 대비 그림 크기

    class PlacedObject
    {
        public MapObjectData data;
        public Vector2Int tile;
        public GameObject view;
        public int healAmount; // 사과 회복량 (놓을 때 정해짐)

        // 레이저만
        public Vector2Int receiver;
        public GameObject receiverView;
        public GameObject beam;
        public bool laserOn;
        public List<Vector2Int> beamTiles = new List<Vector2Int>();
        public List<Vector2Int> blockedTiles = new List<Vector2Int>(); // 레이저가 막아 둔 칸 (끌 때 되돌림)
    }

    Battle battle;
    Map map;
    List<PlacedObject> objects = new List<PlacedObject>();
    // 연필깎이 함정: 다른 장치랑 겹칠 수 있고 밟아도 안 없어져서 칸마다 데미지 따로 저장
    private Dictionary<Vector2Int, int> traps = new Dictionary<Vector2Int, int>();
    private Sprite temporaryAppleSprite;
    private MapObjectData fallbackApple;
    private List<Vector2Int> candidates = new List<Vector2Int>();
    Sprite whiteSprite; // 레이저 빛줄기·폭발용

    int pinTurns;   // 압정: 남은 고정 턴
    int glueTurns;  // 끈적이: 남은 턴
    int gluePenalty;
    bool pinFresh;  // 이번 턴에 막 밟음 → 이번 턴 끝에는 안 깎음 (안 그러면 다음 턴 되기 전에 풀림)
    bool glueFresh;

    public bool IsPinned => pinTurns > 0;
    public int MovePenalty // 끈적이 밟았으면 이동력 줄어드는 만큼
    {
        get
        {
            if (glueTurns > 0)
            {
                return gluePenalty;
            }

            return 0;
        }
    }
    public int PinTurns => pinTurns;
    public int GlueTurns => glueTurns;

    public void Setup(Battle owner, Map battleMap)
    {
        battle = owner;
        map = battleMap;
        map.TilesCreated += PlaceInitialApples;
    }

    // 타일 다 만들어지면 바로 고정 사과 먼저 놓고 랜덤 사과 놓음 (랜덤 순서 맞추려고)
    private void PlaceInitialApples()
    {
        if (map.Placements == null)
        {
            return;
        }

        foreach (MapObjectPlacement entry in map.Placements)
        {
            if (entry == null || entry.objectData == null)
            {
                continue;
            }

            if (entry.objectData.objectType == MapObjectType.Apple && entry.mode == MapObjectPlacementMode.Fixed && CanPlaceApple(entry.position))
            {
                Place(entry.objectData, entry.position, entry.position);
            }
        }

        foreach (MapObjectPlacement entry in map.Placements)
        {
            if (entry == null || entry.objectData == null)
            {
                continue;
            }

            if (entry.objectData.objectType == MapObjectType.Apple && entry.mode == MapObjectPlacementMode.Random)
            {
                PlaceRandom(entry.objectData, entry.randomCount);
            }
        }
    }

    // 나머지 장치는 캐릭터 자리 정해진 다음 프레임에 놓음
    private IEnumerator Start()
    {
        yield return null;
        if (map == null || map.Placements == null)
        {
            yield break;
        }

        foreach (MapObjectPlacement entry in map.Placements)
        {
            if (entry == null || entry.objectData == null || entry.objectData.objectType == MapObjectType.Apple)
            {
                continue;
            }

            if (entry.mode == MapObjectPlacementMode.Fixed)
            {
                if (CanPlaceAt(entry.position))
                {
                    Place(entry.objectData, entry.position, entry.laserReceiverPosition);
                }
            }
            else
            {
                PlaceRandom(entry.objectData, entry.randomCount);
            }
        }
    }

    // 창 사과: 생길지는 PlayerSkills가 정하고 여기선 놓을 칸만 고름
    public void SpawnApple()
    {
        MapObjectData data = Resources.Load<MapObjectData>("MapObjects/Apple");
        if (data == null)
        {
            // 사과 데이터 없으면 기본 그림 + 회복량 1
            if (fallbackApple == null)
            {
                fallbackApple = ScriptableObject.CreateInstance<MapObjectData>();
                fallbackApple.name = "Apple";
                fallbackApple.objectType = MapObjectType.Apple;
            }
            data = fallbackApple;
        }
        PlaceRandom(data, 1);
    }

    // 사과는 장치랑 겹쳐도 되는데 한 칸에 사과 두 개는 안 됨
    private bool CanPlaceApple(Vector2Int tile)
    {
        TileData data;
        if (!map.TryGetTile(tile.x, tile.y, out data))
        {
            return false;
        }

        if (!data.Visitable || !data.CanPlayerGo || data.OnPlayer || data.OnEnemy)
        {
            return false;
        }

        return Find(tile, true) == null; // 사과 이미 있으면 안 됨
    }

    bool CanPlaceAt(Vector2Int tile)
    {
        if (!map.TryGetTile(tile.x, tile.y, out TileData data) || data == null)
        {
            return false;
        }

        return data.Visitable && !data.OnPlayer && !data.OnEnemy && Find(tile) == null;
    }

    // 아이템 쓴 칸에 함정 그림이랑 데미지 넣음
    public bool TryPlaceTrap(ItemData item, Vector2Int tile, Vector3 position, float tileSize)
    {
        if (traps.ContainsKey(tile))
        {
            return false;
        }

        traps.Add(tile, item.value);

        // 판 위 그림: 폴라로이드 아이콘 말고 연필깎이만 오려낸 그림 (Resources/Traps/아이템키), 없으면 아이콘
        Sprite trapSprite = Resources.Load<Sprite>("Traps/" + item.name);

        if (trapSprite == null)
        {
            trapSprite = item.icon;
        }

        if (trapSprite != null)
        {
            GameObject marker = new GameObject("Sharpener");
            marker.transform.SetParent(transform);
            marker.transform.position = position;
            float iconSize = Mathf.Max(trapSprite.bounds.size.x, trapSprite.bounds.size.y);
            marker.transform.localScale = Vector3.one * (tileSize * ObjectSize / iconSize); // 칸의 0.9배
            SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = trapSprite;
            renderer.sortingOrder = 2;
        }
        return true;
    }

    public void TriggerTrap(int x, int y)
    {
        // 함정은 밟아도 전투 끝날 때까지 남음
        if (traps.TryGetValue(new Vector2Int(x, y), out int damage))
        {
            battle.ApplyTrapDamage(damage);
        }
    }

    public bool CanPlacePostIt(Vector2Int tile)
    {
        if (!CanPlaceAt(tile))
        {
            return false;
        }

        TileData data;
        if (!map.TryGetTile(tile.x, tile.y, out data))
        {
            return false;
        }

        if (!data.CanPlayerGo || !data.CanEnemyGo)
        {
            return false;
        }

        return Find(tile, true) == null;
    }

    public bool TryPlacePostIt(Vector2Int tile)
    {
        if (!CanPlacePostIt(tile))
        {
            return false;
        }

        MapObjectData data = Resources.Load<MapObjectData>("MapObjects/PostIt");
        if (data == null)
        {
            return false;
        }

        Place(data, tile, tile);
        return true;
    }

    private void PlaceRandom(MapObjectData data, int count)
    {
        if (count <= 0)
        {
            return;
        }

        // 타일 순서 그대로 둬야 랜덤 결과가 매번 같음
        candidates.Clear();
        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                Vector2Int tile = new Vector2Int(x, y);
                if (data.objectType == MapObjectType.Apple)
                {
                    if (CanPlaceApple(tile))
                    {
                        candidates.Add(tile);
                    }
                }
                else if (CanPlaceAt(tile))
                {
                    TileData cell;
                    if (map.TryGetTile(x, y, out cell) && cell.CanPlayerGo && cell.CanEnemyGo)
                    {
                        candidates.Add(tile);
                    }
                }
            }
        }

        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            int index = Random.Range(0, candidates.Count);
            Vector2Int tile = candidates[index];
            candidates.RemoveAt(index);
            Place(data, tile, tile);
        }
    }

    void Place(MapObjectData data, Vector2Int tile, Vector2Int receiver)
    {
        PlacedObject placed = new PlacedObject();
        placed.data = data;
        placed.tile = tile;
        Sprite sprite = data.sprite;
        bool isApple = data.objectType == MapObjectType.Apple;
        if (isApple)
        {
            placed.healAmount = Mathf.Max(0, data.healAmount);
            if (sprite == null)
            {
                if (temporaryAppleSprite == null)
                {
                    temporaryAppleSprite = CreateAppleSprite();
                }
                sprite = temporaryAppleSprite;
            }
        }

        int order = 3;
        if (isApple)
        {
            order = 5; // 사과가 장치보다 위에 보이게
        }
        placed.view = MakeView(sprite, tile, data.name, order);
        objects.Add(placed);

        if (data.objectType == MapObjectType.PostIt && map.TryGetTile(tile.x, tile.y, out TileData tileData))
        {
            map.SetEnemyPassable(tileData, false);
        }

        // 화약통·레이저 기계는 못 올라감
        if (data.objectType == MapObjectType.PowderBarrel || data.objectType == MapObjectType.PlasmaLaser)
        {
            SetBlocked(tile, true);
        }

        if (data.objectType == MapObjectType.PlasmaLaser)
        {
            SetupLaser(placed, receiver);
        }
    }

    GameObject MakeView(Sprite sprite, Vector2Int tile, string name, int sortingOrder = 3)
    {
        GameObject view = new GameObject(name);
        view.transform.SetParent(transform);

        if (map.TryGetTileWorldPosition(tile.x, tile.y, out Vector3 position))
        {
            view.transform.position = position;
        }

        if (sprite != null)
        {
            SpriteRenderer renderer = view.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder; // 사과가 장치보다 위에 보이게

            Vector3 size = sprite.bounds.size;
            float scale = ObjectSize * Mathf.Min(map.TileWidthSize / size.x, map.TileHeightSize / size.y);
            view.transform.localScale = new Vector3(scale, scale, 1f);
        }

        return view;
    }

    void SetBlocked(Vector2Int tile, bool blocked) // 못 지나가게 / 다시 지나가게
    {
        if (!map.TryGetTile(tile.x, tile.y, out TileData data) || data == null || !data.Visitable)
        {
            return;
        }

        data.CanPlayerGo = !blocked;
        // 포스트잇 있는 칸은 적이 못 감
        bool enemyCanGo = !blocked;
        PlacedObject here = Find(tile);
        if (here != null && here.data.objectType == MapObjectType.PostIt)
        {
            enemyCanGo = false;
        }
        map.SetEnemyPassable(data, enemyCanGo);
    }

    // 지나갈 수 있는지 볼 때랑 적 이동할 때는 사과 무시함. 먹을 때만 찾음
    PlacedObject Find(Vector2Int tile, bool apple = false)
    {
        foreach (PlacedObject placed in objects)
        {
            if (placed.tile == tile && (placed.data.objectType == MapObjectType.Apple) == apple)
            {
                return placed;
            }
        }

        return null;
    }

    void Remove(PlacedObject placed)
    {
        objects.Remove(placed);

        if (placed.view != null)
        {
            Destroy(placed.view);
        }
    }

    // ===== 테스트 창 '상황' 탭: 오브젝트 놓기·지우기 =====

    public bool TestAdd(MapObjectData data, Vector2Int tile, Vector2Int receiver) // 레이저는 receiver = 수신기 칸
    {
        if (data.objectType == MapObjectType.Apple)
        {
            if (!CanPlaceApple(tile))
            {
                return false;
            }
        }
        else if (data.objectType == MapObjectType.PostIt)
        {
            if (!CanPlacePostIt(tile))
            {
                return false;
            }
        }
        else if (!CanPlaceAt(tile))
        {
            return false;
        }

        if (data.objectType == MapObjectType.PlasmaLaser && !CanPlaceAt(receiver))
        {
            return false;
        }

        Place(data, tile, receiver);
        return true;
    }

    public bool TestRemove(Vector2Int tile) // 이 칸 오브젝트 지움 (레이저는 수신기 칸 눌러도 됨)
    {
        PlacedObject found = FindVisibleObject(tile);
        if (found == null)
        {
            return false;
        }

        if (found.data.objectType == MapObjectType.PlasmaLaser)
        {
            SetLaser(found, false); // 막아 둔 줄 칸 풀기
            SetBlocked(found.receiver, false);

            if (found.receiverView != null)
            {
                Destroy(found.receiverView);
            }

            if (found.beam != null)
            {
                Destroy(found.beam);
            }
        }

        if (found.data.objectType == MapObjectType.PowderBarrel || found.data.objectType == MapObjectType.PlasmaLaser)
        {
            SetBlocked(found.tile, false);
        }

        Remove(found);
        if (found.data.objectType == MapObjectType.PostIt)
        {
            TileData tileData;
            if (map.TryGetTile(found.tile.x, found.tile.y, out tileData))
            {
                map.SetEnemyPassable(tileData, tileData.Visitable && tileData.CanPlayerGo);
            }
        }

        return true;
    }

    public string TestPlacementText() // 지금 판 위 오브젝트 위치 목록 (기획서·MapData 옮기기용)
    {
        string text = "";

        foreach (PlacedObject placed in objects)
        {
            text += placed.data.name + " (" + placed.tile.x + "," + placed.tile.y + ")";

            if (placed.receiverView != null)
            {
                text += " → 수신기 (" + placed.receiver.x + "," + placed.receiver.y + ")";
            }

            text += "\n";
        }

        if (text == "")
        {
            text = "(오브젝트 없음)\n";
        }

        return text;
    }

    // ===== 플레이어·적이 칸에 들어옴 =====

    // 그냥 이동, 창 전진, 종이비행기, 웜홀 나올 때 다 이거 씀. HP 꽉 차 있어도 사과는 없어짐
    public bool PlayerEnter(int x, int y, out Vector2Int warpTo)
    {
        warpTo = Vector2Int.zero;
        Vector2Int tile = new Vector2Int(x, y);
        PlacedObject apple = Find(tile, true);
        if (apple != null)
        {
            Remove(apple);
            if (battle.PlayerStats.CurrentHp < battle.PlayerStats.MaxHp)
            {
                battle.ObjectHealPlayer(apple.healAmount);
            }
        }

        // 사과 먹고 나서 같은 칸 웜홀이나 장치도 발동
        PlacedObject placed = Find(tile);
        if (placed == null)
        {
            return false;
        }

        MapObjectType type = placed.data.objectType;

        if (type == MapObjectType.SupplyStation)
        {
            GiveSupply(placed.data);
            Remove(placed); // 한 번 쓰면 사라짐
        }
        else if (type == MapObjectType.Thumbtack)
        {
            pinTurns = Mathf.Max(pinTurns, placed.data.immobilizeTurns);
            pinFresh = true;
            battle.ObjectText(true, "압정! " + placed.data.immobilizeTurns + "턴 고정", new Color(0.4f, 0.4f, 0.45f));
        }
        else if (type == MapObjectType.StickyGlue)
        {
            glueTurns = Mathf.Max(glueTurns, placed.data.stickyLifetimeTurns);
            gluePenalty = placed.data.moveRangePenalty;
            glueFresh = true;
            battle.ObjectText(true, "끈적! 이동력 -" + gluePenalty, new Color(0.45f, 0.45f, 0.5f));
        }
        else if (type == MapObjectType.Wormhole)
        {
            return TryWarpTile(true, out warpTo);
        }

        return false;
    }

    // 적이 x,y에 들어옴. 웜홀만 적에게도 먹힘
    // 적이 들어간 칸 확인 (이동이랑 연출은 Battle이 함)
    public bool EnemyEnter(int x, int y, out Vector2Int warpTo)
    {
        warpTo = Vector2Int.zero;
        PlacedObject placed = Find(new Vector2Int(x, y));

        if (placed == null || placed.data.objectType != MapObjectType.Wormhole)
        {
            return false;
        }

        return TryWarpTile(false, out warpTo);
    }

    bool TryWarpTile(bool forPlayer, out Vector2Int warpTo) // 웜홀 도착 칸: 빈 칸 중 랜덤 (다른 오브젝트 없는 곳)
    {
        List<Vector2Int> free = new List<Vector2Int>();

        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                if (!map.TryGetTile(x, y, out TileData data) || data == null)
                {
                    continue;
                }

                bool canGo = data.CanEnemyGo;
                if (forPlayer)
                {
                    canGo = data.CanPlayerGo;
                }

                if (data.Visitable && canGo && !data.OnPlayer && !data.OnEnemy && Find(new Vector2Int(x, y)) == null)
                {
                    free.Add(new Vector2Int(x, y));
                }
            }
        }

        warpTo = Vector2Int.zero;

        if (free.Count == 0)
        {
            return false;
        }

        warpTo = free[Random.Range(0, free.Count)];
        return true;
    }

    void GiveSupply(MapObjectData data)
    {
        if (data.supplyRewards == null || data.supplyRewards.Count == 0)
        {
            return;
        }

        SupplyReward reward = data.supplyRewards[Random.Range(0, data.supplyRewards.Count)];
        Color green = new Color(0.2f, 0.65f, 0.25f);

        if (reward.type == SupplyRewardType.Heal)
        {
            battle.ObjectHealPlayer(reward.amount);
            battle.ObjectText(true, "보급! HP +" + reward.amount, green);
        }
        else if (reward.type == SupplyRewardType.IncreaseMaxHp)
        {
            battle.PlayerStats.AddMaxHeal(reward.amount);
            battle.ObjectHealPlayer(0);
            battle.ObjectText(true, "보급! 최대 HP +" + reward.amount, green);
        }
        else if (reward.type == SupplyRewardType.IncreaseAttack)
        {
            battle.attackBonus += reward.amount;
            battle.ObjectText(true, "보급! 공격력 +" + reward.amount, green);
        }
        else if (reward.type == SupplyRewardType.IncreaseMoveRange)
        {
            battle.moveBonus += reward.amount;
            battle.ObjectText(true, "보급! 이동력 +" + reward.amount, green);
        }
        else if (reward.type == SupplyRewardType.GiveItem)
        {
            string key = reward.itemId;

            if (string.IsNullOrEmpty(key)) // 비어 있으면 아무 아이템
            {
                List<ItemData> all = ItemDatabase.Unlocked(4); // 상점에 나오는 진짜 아이템만 (테스트 아이템 빼고)

                if (all.Count > 0)
                {
                    key = all[Random.Range(0, all.Count)].name;
                }
            }

            ItemData item = ItemDatabase.Get(key);

            if (item != null)
            {
                Inventory.ItemPlus(key);
                battle.ObjectText(true, "보급! " + item.itemName.Replace("\n", " ") + " 획득", green);
            }
        }
    }

    // ===== 턴 =====

    // 턴 끝날 때 Battle.EndTurn이 부름. 몇 턴 가는 효과들 남은 턴 줄임
    public void TickTurn() // 턴 끝날 때
    {
        if (pinFresh)
        {
            pinFresh = false;
        }
        else if (pinTurns > 0)
        {
            pinTurns--;
        }

        if (glueFresh)
        {
            glueFresh = false;
        }
        else if (glueTurns > 0)
        {
            glueTurns--;
        }
    }

    // ===== 공격이 닿음 (화약통, 레이저) =====

    // 공격 범위에 화약통이나 레이저 있으면 발동 (플레이어, 적 공격 둘 다)
    public void HitTiles(List<Vector2Int> tiles)
    {
        if (tiles == null)
        {
            return;
        }

        List<PlacedObject> barrels = new List<PlacedObject>();
        List<PlacedObject> lasers = new List<PlacedObject>();

        foreach (PlacedObject placed in objects)
        {
            bool hit = tiles.Contains(placed.tile);

            if (placed.data.objectType == MapObjectType.PlasmaLaser)
            {
                hit = hit || tiles.Contains(placed.receiver);

                if (hit)
                {
                    lasers.Add(placed);
                }
            }
            else if (placed.data.objectType == MapObjectType.PowderBarrel && hit)
            {
                barrels.Add(placed);
            }
        }

        foreach (PlacedObject barrel in barrels)
        {
            Explode(barrel);
        }

        foreach (PlacedObject laser in lasers)
        {
            SetLaser(laser, !laser.laserOn);
        }
    }

    void Explode(PlacedObject barrel)
    {
        if (!objects.Contains(barrel)) // 이미 터짐 (연쇄)
        {
            return;
        }

        Remove(barrel);
        SetBlocked(barrel.tile, false);

        int radius = barrel.data.explosionRadius;
        int damage = barrel.data.explosionDamage;

        if (map.TryGetTileWorldPosition(barrel.tile.x, barrel.tile.y, out Vector3 center))
        {
            StartCoroutine(Boom(center, (radius * 2 + 1) * map.TileWidthSize));
        }

        battle.ObjectShake();

        // 범위 안 플레이어·적 피해
        Vector2Int playerTile = new Vector2Int(map.PlayerTileX, map.PlayerTileY);
        Vector2Int enemyTile = new Vector2Int(map.EnemyTileX, map.EnemyTileY);

        if (InRange(barrel.tile, playerTile, radius) && damage > 0)
        {
            battle.ObjectDamagePlayer(damage);
        }

        if (map.HasEnemyTile && InRange(barrel.tile, enemyTile, radius) && damage > 0)
        {
            battle.ObjectDamageEnemy(damage);
        }

        // 옆 화약통도 터짐
        List<PlacedObject> nearBarrels = new List<PlacedObject>();

        foreach (PlacedObject placed in objects)
        {
            if (placed.data.objectType == MapObjectType.PowderBarrel && InRange(barrel.tile, placed.tile, radius))
            {
                nearBarrels.Add(placed);
            }
        }

        foreach (PlacedObject near in nearBarrels)
        {
            Explode(near);
        }
    }

    bool InRange(Vector2Int center, Vector2Int tile, int radius)
    {
        return Mathf.Abs(center.x - tile.x) <= radius && Mathf.Abs(center.y - tile.y) <= radius;
    }

    IEnumerator Boom(Vector3 center, float size) // 주황 동그라미가 커지면서 사라짐
    {
        GameObject boom = new GameObject("Boom");
        boom.transform.position = center;
        SpriteRenderer renderer = boom.AddComponent<SpriteRenderer>();
        renderer.sprite = WhiteCircle();
        renderer.sortingOrder = 12;

        float time = 0f;

        while (time < 0.4f)
        {
            time += Time.deltaTime;
            float rate = time / 0.4f;
            float now = size * (0.3f + rate * 0.7f);
            boom.transform.localScale = new Vector3(now, now, 1f);
            renderer.color = new Color(1f, 0.55f, 0.1f, 0.8f * (1f - rate));
            yield return null;
        }

        Destroy(boom);
    }

    // ===== 레이저 =====

    void SetupLaser(PlacedObject laser, Vector2Int receiver)
    {
        laser.receiver = receiver;

        // 발신기와 수신기가 같은 줄(가로나 세로)이어야 함
        if (receiver == laser.tile || (receiver.x != laser.tile.x && receiver.y != laser.tile.y))
        {
            Debug.LogWarning("플라즈마 레이저: 수신기 칸이 발신기와 같은 줄이 아님 " + laser.tile + " → " + receiver);
            return;
        }

        laser.receiverView = MakeView(laser.data.sprite, receiver, "LaserReceiver");
        laser.receiverView.transform.localScale = new Vector3(-laser.receiverView.transform.localScale.x, laser.receiverView.transform.localScale.y, 1f); // 마주 보게
        SetBlocked(receiver, true);

        // 사이 칸들
        Vector2Int step = new Vector2Int((int)Mathf.Sign(receiver.x - laser.tile.x), (int)Mathf.Sign(receiver.y - laser.tile.y));

        if (receiver.x == laser.tile.x)
        {
            step.x = 0;
        }

        if (receiver.y == laser.tile.y)
        {
            step.y = 0;
        }

        for (Vector2Int tile = laser.tile + step; tile != receiver; tile += step)
        {
            laser.beamTiles.Add(tile);
        }

        // 빛줄기 그림
        if (map.TryGetTileWorldPosition(laser.tile.x, laser.tile.y, out Vector3 start) &&
            map.TryGetTileWorldPosition(receiver.x, receiver.y, out Vector3 end))
        {
            laser.beam = new GameObject("LaserBeam");
            laser.beam.transform.SetParent(transform);
            laser.beam.transform.position = (start + end) / 2f;

            SpriteRenderer renderer = laser.beam.AddComponent<SpriteRenderer>();
            renderer.sprite = WhiteSquare();
            renderer.color = new Color(1f, 0.15f, 0.25f, 0.75f);
            renderer.sortingOrder = 4;

            Vector3 line = end - start;
            float angle = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
            laser.beam.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            laser.beam.transform.localScale = new Vector3(line.magnitude, map.TileHeightSize * 0.15f, 1f);
        }

        SetLaser(laser, laser.data.laserStartsOn);
    }

    void SetLaser(PlacedObject laser, bool on)
    {
        if (laser.beam == null)
        {
            return;
        }

        laser.laserOn = on;
        laser.beam.SetActive(on);

        if (on)
        {
            // 사람이 없는 칸은 막고, 줄 위에 있는 사람은 피해
            foreach (Vector2Int tile in laser.beamTiles)
            {
                if (!map.TryGetTile(tile.x, tile.y, out TileData data) || data == null)
                {
                    continue;
                }

                if (data.OnPlayer)
                {
                    battle.ObjectDamagePlayer(laser.data.laserContactDamage);
                }
                else if (data.OnEnemy)
                {
                    battle.ObjectDamageEnemy(laser.data.laserContactDamage);
                }
                else if (data.Visitable && data.CanPlayerGo)
                {
                    SetBlocked(tile, true);
                    laser.blockedTiles.Add(tile);
                }
            }

            if (Time.timeSinceLevelLoad > 1f) // 시작할 때 켜진 건 글자 안 띄움
            {
                battle.ObjectText(true, "레이저 ON", new Color(0.9f, 0.15f, 0.25f));
            }
        }
        else
        {
            foreach (Vector2Int tile in laser.blockedTiles)
            {
                SetBlocked(tile, false);
            }

            laser.blockedTiles.Clear();
        }
    }

    // 테스트 창에서 지울 때: 툴팁이랑 똑같이 맨 위에 있는 거부터 찾음 (사과 → 장치 → 레이저 수신기)
    private PlacedObject FindVisibleObject(Vector2Int tile)
    {
        PlacedObject apple = Find(tile, true);
        if (apple != null)
        {
            return apple;
        }

        foreach (PlacedObject placed in objects)
        {
            if (placed.tile == tile || (placed.receiverView != null && placed.receiver == tile))
            {
                return placed;
            }
        }
        return null;
    }

    public bool TryGetObjectInfo(Vector2Int tile, out MapObjectData data, out bool laserOn, out int healAmount)
    {
        PlacedObject placed = FindVisibleObject(tile);
        if (placed == null)
        {
            data = null;
            laserOn = false;
            healAmount = 0;
            return false;
        }

        data = placed.data;
        laserOn = placed.laserOn;
        healAmount = placed.healAmount;
        return true;
    }

    private void OnDestroy()
    {
        if (map != null)
        {
            map.TilesCreated -= PlaceInitialApples;
        }
        if (fallbackApple != null)
        {
            Destroy(fallbackApple);
        }
        if (temporaryAppleSprite != null)
        {
            Destroy(temporaryAppleSprite.texture);
            Destroy(temporaryAppleSprite);
        }
    }

    private static Sprite CreateAppleSprite()
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 pixel = new Vector2(x, y);
                // 동그라미 두 개 겹쳐서 사과 몸통
                bool body = false;
                if (Vector2.SqrMagnitude(pixel - new Vector2(6, 6)) <= 25)
                {
                    body = true;
                }
                if (Vector2.SqrMagnitude(pixel - new Vector2(10, 6)) <= 25)
                {
                    body = true;
                }

                Color color = Color.clear;
                if (body)
                {
                    color = new Color32(222, 43, 52, 255);
                }
                if (x == 8 && y >= 11 && y <= 14)
                {
                    color = new Color32(113, 68, 35, 255);
                }
                if (y >= 13 && x > 8 && x - 9 <= y - 12)
                {
                    color = new Color32(82, 166, 57, 255);
                }

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    // ===== 그림 =====

    Sprite WhiteSquare()
    {
        if (whiteSprite == null)
        {
            Texture2D texture = new Texture2D(4, 4);
            Color[] pixels = new Color[16];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            whiteSprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f); // 1 x 1 크기
        }

        return whiteSprite;
    }

    Sprite circleSprite;

    Sprite WhiteCircle()
    {
        if (circleSprite == null)
        {
            Texture2D texture = new Texture2D(32, 32);

            for (int x = 0; x < 32; x++)
            {
                for (int y = 0; y < 32; y++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
                    if (distance <= 15.5f)
                    {
                        texture.SetPixel(x, y, Color.white); // 동그라미 안
                    }
                    else
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                }
            }

            texture.Apply();
            circleSprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f); // 1 x 1 크기
        }

        return circleSprite;
    }
}
