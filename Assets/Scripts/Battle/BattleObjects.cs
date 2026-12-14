using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 판 위 오브젝트 (11주차 기획 기준). 사과는 원래대로 Map이 따로 함
//  - 보급 스테이션: 플레이어가 올라가면 보상 하나 랜덤 (한 번 쓰면 사라짐)
//  - 압정: 플레이어가 올라가면 immobilizeTurns 턴 동안 이동 못 함
//  - 끈적이: 플레이어가 올라가면 stickyLifetimeTurns 턴 동안 이동력 -moveRangePenalty
//  - 웜홀: 플레이어나 적이 올라가면 빈 칸 아무 데나로 이동
//  - 화약통: 플레이어나 적 공격이 닿으면 터짐 (주변 explosionRadius 칸, explosionDamage 피해, 옆 화약통도 같이)
//  - 플라즈마 레이저: 발신기~수신기 사이 레이저. 켜져 있으면 못 지나가고, 켜질 때 그 줄에 있으면 피해. 공격이 닿으면 켜짐/꺼짐
// 배치는 MapData.objectPlacements (Fixed = position 칸, Random = randomCount 개)
// Battle.Start에서 저절로 붙음
public class BattleObjects : MonoBehaviour
{
    public const float ObjectSize = 0.9f; // 칸 크기 대비 그림 크기

    class PlacedObject
    {
        public MapObjectData data;
        public Vector2Int tile;
        public GameObject view;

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
    Sprite whiteSprite; // 레이저 빛줄기·폭발용

    int pinTurns;   // 압정: 남은 고정 턴
    int glueTurns;  // 끈적이: 남은 턴
    int gluePenalty;
    bool pinFresh;  // 이번 턴에 막 밟음 → 이번 턴 끝에는 안 깎음 (안 그러면 다음 턴 되기 전에 풀림)
    bool glueFresh;

    public bool IsPinned => pinTurns > 0;
    public int MovePenalty => glueTurns > 0 ? gluePenalty : 0;
    public int PinTurns => pinTurns;
    public int GlueTurns => glueTurns;

    public void Setup(Battle owner, Map battleMap)
    {
        battle = owner;
        map = battleMap;
        StartCoroutine(PlaceAfterMap());
    }

    IEnumerator PlaceAfterMap() // 맵·플레이어·적 자리가 정해진 다음에 놓음
    {
        yield return null;
        PlaceAll();
    }

    // ===== 배치 =====

    void PlaceAll()
    {
        if (map.Placements == null)
        {
            return;
        }

        foreach (MapObjectPlacement placement in map.Placements)
        {
            if (placement == null || placement.objectData == null)
            {
                continue;
            }

            if (placement.objectData.objectType == MapObjectType.Apple) // 사과는 Map이 함
            {
                continue;
            }

            if (placement.mode == MapObjectPlacementMode.Fixed)
            {
                if (CanPlaceAt(placement.position))
                {
                    Place(placement.objectData, placement.position, placement.laserReceiverPosition);
                }
            }
            else
            {
                for (int i = 0; i < placement.randomCount; i++)
                {
                    Vector2Int tile;

                    if (TryRandomFreeTile(out tile))
                    {
                        Place(placement.objectData, tile, tile);
                    }
                }
            }
        }
    }

    bool CanPlaceAt(Vector2Int tile)
    {
        if (!map.TryGetTile(tile.x, tile.y, out TileData data) || data == null)
        {
            return false;
        }

        return data.Visitable && !data.OnPlayer && !data.OnEnemy && Find(tile) == null;
    }

    public bool CanPlacePostIt(Vector2Int tile)
    {
        return CanPlaceAt(tile) && map.TryGetTile(tile.x, tile.y, out TileData data) &&
            data.CanPlayerGo && data.CanEnemyGo && !map.HasApple(tile.x, tile.y);
    }

    public bool TryPlacePostIt(Vector2Int tile)
    {
        if (!CanPlacePostIt(tile))
            return false;

        MapObjectData data = Resources.Load<MapObjectData>("MapObjects/PostIt");
        if (data == null)
            return false;

        Place(data, tile, tile);
        return true;
    }

    bool TryRandomFreeTile(out Vector2Int tile)
    {
        List<Vector2Int> free = new List<Vector2Int>();

        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                Vector2Int candidate = new Vector2Int(x, y);

                if (CanPlaceAt(candidate) && map.TryGetTile(x, y, out TileData data) && data.CanPlayerGo && data.CanEnemyGo)
                {
                    free.Add(candidate);
                }
            }
        }

        tile = Vector2Int.zero;

        if (free.Count == 0)
        {
            return false;
        }

        tile = free[Random.Range(0, free.Count)];
        return true;
    }

    void Place(MapObjectData data, Vector2Int tile, Vector2Int receiver)
    {
        PlacedObject placed = new PlacedObject();
        placed.data = data;
        placed.tile = tile;
        placed.view = MakeView(data.sprite, tile, data.name);
        objects.Add(placed);

        if (data.objectType == MapObjectType.PostIt && map.TryGetTile(tile.x, tile.y, out TileData tileData))
            map.SetEnemyPassable(tileData, false);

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

    GameObject MakeView(Sprite sprite, Vector2Int tile, string name)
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
            renderer.sortingOrder = 3; // 타일 위, 적·플레이어 아래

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
        map.SetEnemyPassable(data, !blocked && Find(tile)?.data.objectType != MapObjectType.PostIt);
    }

    PlacedObject Find(Vector2Int tile)
    {
        foreach (PlacedObject placed in objects)
        {
            if (placed.tile == tile)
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
        if (data.objectType == MapObjectType.PostIt ? !CanPlacePostIt(tile) : !CanPlaceAt(tile))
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
        PlacedObject found = null;

        foreach (PlacedObject placed in objects)
        {
            if (placed.tile == tile || (placed.receiverView != null && placed.receiver == tile))
            {
                found = placed;
            }
        }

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
        if (found.data.objectType == MapObjectType.PostIt &&
            map.TryGetTile(found.tile.x, found.tile.y, out TileData tileData))
            map.SetEnemyPassable(tileData, tileData.Visitable && tileData.CanPlayerGo);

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

    // 플레이어가 x,y에 들어옴. 웜홀이면 도착 칸을 돌려줌 (true)
    public bool PlayerEnter(int x, int y, out Vector2Int warpTo)
    {
        warpTo = Vector2Int.zero;
        PlacedObject placed = Find(new Vector2Int(x, y));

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

                bool canGo = forPlayer ? data.CanPlayerGo : data.CanEnemyGo;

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

    // ===== 마우스 올리면 툴팁 =====

    bool showingTip; // 내가 띄운 툴팁인지 (아이템 툴팁 안 건드리게)

    bool PickingTile() // 칸 고르는 중 (이동 칸, 공격 방향, 아이템 쓸 칸) → 툴팁 안 띄움
    {
        if (battle == null)
        {
            return false;
        }

        if (battle.CurrentStep == Battle.Battle_Step.SelectDirection || battle.CurrentStep == Battle.Battle_Step.SelectAttack)
        {
            return true;
        }

        return battle.Items != null && battle.Items.IsTargeting;
    }

    void OnDisable() // 전투 끝나서 꺼질 때 내가 띄운 툴팁 끄기
    {
        if (showingTip)
        {
            ItemTooltip.Hide(this);
            showingTip = false;
        }
    }

    void Update()
    {
        string title;
        string body;

        if (battle != null && (battle.TryGetCharacterStatusTooltip(out title, out body) ||
            (!PickingTile() && TryMouseObject(out title, out body))))
        {
            ItemTooltip.ShowText(title, body, this);
            showingTip = true;
        }
        else if (showingTip)
        {
            ItemTooltip.Hide(this);
            showingTip = false;
        }
    }

    bool TryMouseObject(out string title, out string body)
    {
        title = "";
        body = "";

        Camera camera = Camera.main;

        if (Mouse.current == null || camera == null || map == null)
        {
            return false;
        }

        Vector3 mouse = camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        // 마우스가 어느 칸 위인지 (칸 가운데에서 반 칸 안쪽)
        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                if (!map.TryGetTileWorldPosition(x, y, out Vector3 center))
                {
                    continue;
                }

                if (Mathf.Abs(mouse.x - center.x) > map.TileWidthSize / 2f || Mathf.Abs(mouse.y - center.y) > map.TileHeightSize / 2f)
                {
                    continue;
                }

                return TryTileText(new Vector2Int(x, y), out title, out body);
            }
        }

        return false;
    }

    bool TryTileText(Vector2Int tile, out string title, out string body)
    {
        title = "";
        body = "";

        if (map.HasApple(tile.x, tile.y))
        {
            title = "사과";
            body = "밟으면 HP가 1 회복됩니다.\n창 공격 시 일정 확률로 생성됩니다.";
            return true;
        }

        foreach (PlacedObject placed in objects)
        {
            bool here = placed.tile == tile;

            if (placed.data.objectType == MapObjectType.PlasmaLaser)
            {
                here = here || (placed.receiverView != null && placed.receiver == tile);
            }

            if (!here)
            {
                continue;
            }

            MapObjectData data = placed.data;

            if (data.objectType == MapObjectType.SupplyStation)
            {
                title = "보급 스테이션";
                body = "밟으면 보급 효과 1개를 무작위로 획득합니다.\n(이동력, HP 회복, 최대 HP, 공격력, 아이템)";
            }
            else if (data.objectType == MapObjectType.Thumbtack)
            {
                title = "압정";
                body = "밟으면 " + data.immobilizeTurns + "턴 동안 고정됩니다.\n고정 중에는 일반 이동을 할 수 없습니다.";
            }
            else if (data.objectType == MapObjectType.StickyGlue)
            {
                title = "끈적이";
                body = "밟으면 이동력이 " + data.moveRangePenalty + " 감소합니다.\n" + data.stickyLifetimeTurns + "턴 뒤 사라집니다.";
            }
            else if (data.objectType == MapObjectType.Wormhole)
            {
                title = "웜홀";
                body = "플레이어나 적이 밟으면 무작위 칸으로 이동합니다.";
            }
            else if (data.objectType == MapObjectType.PowderBarrel)
            {
                int size = data.explosionRadius * 2 + 1;
                title = "화약통";
                body = "공격이 닿으면 폭발합니다.\n주변 " + size + "x" + size + " 칸에 " + data.explosionDamage + " 피해를 줍니다.";
            }
            else if (data.objectType == MapObjectType.PostIt)
            {
                title = "포스트잇";
                body = "플레이어만 이 칸을 통과할 수 있습니다.";
            }
            else if (data.objectType == MapObjectType.PlasmaLaser)
            {
                string state = placed.laserOn ? "켜짐" : "꺼짐";
                title = "플라즈마 레이저 (" + state + ")";
                body = "켜져 있으면 가로질러 이동할 수 없고, 닿으면 " + data.laserContactDamage + " 피해를 받습니다.\n공격하면 켜짐/꺼짐이 전환됩니다.";
            }

            return title != "";
        }

        return false;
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
                    texture.SetPixel(x, y, distance <= 15.5f ? Color.white : Color.clear);
                }
            }

            texture.Apply();
            circleSprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f); // 1 x 1 크기
        }

        return circleSprite;
    }
}
