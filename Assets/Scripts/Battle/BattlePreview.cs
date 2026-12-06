using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class BattlePreview : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [SerializeField] private LayerMask tileLayer;

    public Battle battle;
    public Map map;

    private SpriteRenderer[,] tileFill;
    private TMP_Text[,] tileText;
    private Color[,] originalTileColors;

    private bool[,] reachableTiles;

    public Color movePreviewColor; // 지금은 안 씀 (이동도 attackPreviewColor)
    public Color attackPreviewColor;

    // 공격 미리보기용: 지금 고른 무기, 마지막으로 칠한 방향, 마우스가 올라간 칸
    private WeaponData currentWeapon;
    private Vector2Int lastDirection;
    private int lastTileX;
    private int lastTileY;

    // 공격할 때 Battle이 가져감: 지금 빨갛게 칠한 칸들, 공격 방향
    private List<Vector2Int> attackTiles = new List<Vector2Int>();
    public List<Vector2Int> AttackTiles => attackTiles;
    public Vector2Int AttackDirection => lastDirection;
    public Vector2Int MouseTile => new Vector2Int(lastTileX, lastTileY); // 마법 공격 중심 칸
    public Camera MainCamera => mainCamera;   // BattleTileFx가 씀
    public LayerMask TileLayer => tileLayer;
    public BattleTileFx TileFx;               // 클릭 연출 (Battle.Start에서 넣어줌)
    public static bool TestBlockInput;        // 테스트 창이 판 클릭을 쓰는 동안 true

    public bool TryMouseTile(out int x, out int y) // 마우스 밑 칸 (테스트 창이 씀)
    {
        x = 0;
        y = 0;

        if (Mouse.current == null || mainCamera == null)
            return false;

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, tileLayer);

        return hit.collider != null && map.TryGetTileCoordinate(hit.collider, out x, out y);
    }

    private void Awake()
    {
        if (map == null)
        {
            Debug.LogError("BattlePreview에 Map이 지정되지 않았습니다.");
            enabled = false;
            return;
        }

        tileFill = new SpriteRenderer[map.Width, map.Height];
        tileText = new TMP_Text[map.Width, map.Height];
        originalTileColors = new Color[map.Width, map.Height];
    }

    private void Update()
    {
        if (Mouse.current == null || mainCamera == null || map == null || battle == null)
            return;

        if (TestBlockInput) // 테스트 창 '상황' 탭에서 판을 클릭해 옮기는 중
            return;

        if (battle.Items != null && battle.Items.IsTargeting)
        {
            if (Mouse.current.rightButton.wasPressedThisFrame)
                battle.Items.CancelTargeting();
            else if (Mouse.current.leftButton.wasPressedThisFrame &&
                     (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                Ray itemRay = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                RaycastHit2D itemHit = Physics2D.GetRayIntersection(itemRay, Mathf.Infinity, tileLayer);
                if (itemHit.collider != null && map.TryGetTileCoordinate(itemHit.collider, out int itemX, out int itemY))
                    battle.Items.TryUseTarget(itemX, itemY);
            }

            return;
        }

        if (WantsBack()) // 뒤로가기 (바깥 클릭, 우클릭, ESC)
        {
            battle.GoBack();
            return;
        }

        RefreshAttackPreview();
        if (Mouse.current.leftButton.wasPressedThisFrame &&
            battle.CurrentStep == Battle.Battle_Step.SelectAttack)
        {
            if (TileFx != null)
                TileFx.ClickOk(lastTileX, lastTileY); // 누른 칸 테두리 퍼짐

            battle.AttackPlayer();
            return;
        }

        if (!Mouse.current.leftButton.wasPressedThisFrame ||
            battle.CurrentStep != Battle.Battle_Step.SelectDirection)
            return;

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, tileLayer);
        
        if (hit.collider == null ||
            !map.TryGetTileCoordinate(hit.collider, out int x, out int y))
            return;

        PlayerMovePreview();
        if (!CanMoveTo(x, y))
        {
            if (TileFx != null && !(x == map.PlayerTileX && y == map.PlayerTileY)) // 못 가는 칸: 빨갛게 깜빡 + 이유
            {
                TileFx.ClickBad(x, y);
                UiJuice.Toast("갈 수 없는 칸이에요");
            }
            return;
        }

        if (TileFx != null)
            TileFx.ClickOk(x, y);

        battle.MovePlayer(x, y);

    }

    // 뒤로가기 할지: 우클릭·ESC는 언제나, 왼쪽 클릭은 바깥을 눌렀을 때
    //  - 이동 고르는 중 / 공격 방향 고르는 중: 판 밖(칸이 아닌 곳)을 누름
    //  - 무기 고르는 중: 무기 창(UI) 말고 아무 데나 누름
    private bool WantsBack()
    {
        Battle.Battle_Step step = battle.CurrentStep;

        if (step != Battle.Battle_Step.SelectDirection &&
            step != Battle.Battle_Step.SelectWeapon &&
            step != Battle.Battle_Step.SelectAttack)
            return false;

        if (Mouse.current.rightButton.wasPressedThisFrame)
            return true;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            return true;

        if (!Mouse.current.leftButton.wasPressedThisFrame)
            return false;

        bool onUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (onUi) // 버튼 누른 거면 뒤로 안 감
            return false;

        if (step == Battle.Battle_Step.SelectWeapon)
            return true;

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, tileLayer);
        bool onTile = hit.collider != null && map.TryGetTileCoordinate(hit.collider, out int x, out int y);

        return !onTile;
    }

    private Vector2Int Rotate(Vector2Int cell, int direction)
    {
        if (direction == 0) 
        {
            Vector2Int directionChangeCell = new Vector2Int(cell.x, cell.y);
            return directionChangeCell;
        }
        else if (direction == 1)
        {
            Vector2Int directionChangeCell = new Vector2Int(-cell.x, -cell.y);
            return directionChangeCell;
        }
        else if (direction == 2)
        {
            Vector2Int directionChangeCell = new Vector2Int(cell.y, -cell.x);
            return directionChangeCell;
        }
        else // (direction == 3)
        {
            Vector2Int directionChangeCell = new Vector2Int(-cell.y, cell.x);
            return directionChangeCell;
        }
        
    }
    private Vector2Int GetMouseDirection(Vector2Int targetTile)
    {
        Vector2Int playerTile = new Vector2Int(map.PlayerTileX, map.PlayerTileY);

        int dx = lastTileX - playerTile.x ;
        int dy = lastTileY - playerTile.y ;

        if (Mathf.Abs(dy) > Mathf.Abs(dx))
        {
            if (dy > 0) { Vector2Int RotateTile = Rotate(targetTile, 0); return RotateTile; }
            else { Vector2Int RotateTile = Rotate(targetTile, 1); return RotateTile; }
        }
        else // dx < dy 
        {
            if (dx > 0) { Vector2Int RotateTile = Rotate(targetTile, 2); return RotateTile; }
            else { Vector2Int RotateTile = Rotate(targetTile, 3); return RotateTile; }
        }
    }

    public void PlayerAttackPreview(WeaponData weapon)
    {
        currentWeapon = weapon;
        lastDirection = GetMouseDirection(Vector2Int.up);

        CleanPreviewColor();
        attackTiles.Clear();

        Vector2Int playerTile = new Vector2Int(map.PlayerTileX, map.PlayerTileY);
        
        if (weapon.weaponType == WeaponType.Magic)
        {
            foreach (AttackCell attackCell in weapon.weaponRD)
            {
                Vector2Int targetTile = attackCell.cell;
                Vector2Int curruentTile = new Vector2Int (lastTileX, lastTileY);
                Vector2Int getMousePosition = GetMouseDirection(targetTile) + curruentTile;

                attackTiles.Add(getMousePosition);
                Paint(getMousePosition.x, getMousePosition.y, attackPreviewColor);
            }
        }

        else
        {
            foreach (AttackCell attackCell in weapon.weaponRD)
            {
                Vector2Int targetTile = attackCell.cell;
                Vector2Int getMouseDirection = playerTile + GetMouseDirection(targetTile);

                attackTiles.Add(getMouseDirection);
                Paint(getMouseDirection.x, getMouseDirection.y, attackPreviewColor);
            }
        }
    }

    private void UpdateMouseTile()
    {
        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, tileLayer);

        if (hit.collider != null && map.TryGetTileCoordinate(hit.collider, out int x, out int y))
        {
            lastTileX = x;
            lastTileY = y;
        }
    }

    private void RefreshAttackPreview()
    {
        int previousX = lastTileX;
        int previousY = lastTileY;

        UpdateMouseTile();

        if (battle.CurrentStep != Battle.Battle_Step.SelectAttack)
            return;
        if (currentWeapon == null)
            return;

        if (currentWeapon.weaponType == WeaponType.Magic)
        {
            if (lastTileX != previousX || lastTileY != previousY)
                PlayerAttackPreview(currentWeapon);
            return;
        }

        Vector2Int direction = GetMouseDirection(Vector2Int.up);
        if (direction == lastDirection)
            return;

        lastDirection = direction;
        PlayerAttackPreview(currentWeapon);
    }


    public void PlayerMovePreview()
    {
        reachableTiles = CalculateMoveRange();
        ShowMovePreview(reachableTiles);
    }

    public bool CanMoveTo(int x, int y)
    {
        return reachableTiles != null &&
               x >= 0 && x < reachableTiles.GetLength(0) &&
               y >= 0 && y < reachableTiles.GetLength(1) &&
               reachableTiles[x, y] &&
               map != null && map.TryGetTile(x, y, out TileData tile) &&
               tile.Visitable && tile.CanPlayerGo && !tile.OnEnemy;
    }

    public void CleanPreviewColor()
    {
        reachableTiles = null;
        ResetPreviewColors();
    }

    private bool[,] CalculateMoveRange()
    {
        if (map == null || battle == null || !map.HasPlayerTile)
            return null;

        var PlayerMovePower = battle.Moverange();
        Vector2Int playerTile = new Vector2Int(map.PlayerTileX, map.PlayerTileY);

        if (!map.TryGetTile(playerTile.x, playerTile.y, out _))
            return null;

        Vector2Int[] directions =
        {
            new Vector2Int (0,1),
            new Vector2Int (0,-1), 
            new Vector2Int (-1,0), 
            new Vector2Int (1,0), 
        };

        int[,] distance = new int[map.Width, map.Height];
        bool[,] isVisited = new bool [map.Width, map.Height];


        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        distance[playerTile.x, playerTile.y] = 0;
        isVisited[playerTile.x, playerTile.y] = true;
        queue.Enqueue(playerTile); // eu1 

        while (queue.Count > 0)
        {

            Vector2Int startTile = queue.Dequeue();
            int currentDistance = distance[startTile.x, startTile.y];

            if (currentDistance >= PlayerMovePower)
                continue;

            for (int i = 0; i < directions.Length; i++)
            {
                Vector2Int neighborTile = startTile + directions[i];

                if(!map.TryGetTile(neighborTile.x, neighborTile.y, out TileData tile))
                {
                    continue;
                }

                if (isVisited[neighborTile.x, neighborTile.y])
                    continue;

                if (!tile.Visitable || !tile.CanPlayerGo)
                    continue;
                isVisited[neighborTile.x, neighborTile.y] = true;

                distance[neighborTile.x, neighborTile.y] = currentDistance + 1;


                queue.Enqueue(neighborTile);
            }
        }
        isVisited[playerTile.x, playerTile.y] = false;
        return isVisited;
    }
    private void ShowMovePreview(bool[,] moveRange)
    {
        ResetPreviewColors();
        if (moveRange == null)
            return;

        for (int x = 0; x < moveRange.GetLength(0); x++)
        {
            for (int y = 0; y < moveRange.GetLength(1); y++)
            {
                if (moveRange[x, y] && CanMoveTo(x, y))
                    Paint(x, y, attackPreviewColor); // 플레이어 이동도 공격 미리보기와 같은 색
            }
        }
    }

    public void AddTile(
        int x,
        int y,
        SpriteRenderer fill,
        TMP_Text tileDamage)
    {
        tileFill[x, y] = fill;
        tileText[x, y] = tileDamage;
        originalTileColors[x, y] = fill.color;
    }
    private void Paint(int x, int y, Color color)
    {
        if (x < 0 || x >= map.Width ||
            y < 0 || y >= map.Height)
        {
            return;
        }

        if (tileFill[x, y] == null)
            return;

        tileFill[x, y].color = color;
    }

    public void PaintEnemyAttack(List<Vector2Int> tiles) // 적 공격 칸 칠하기
    {
        foreach (Vector2Int tile in tiles)
            Paint(tile.x, tile.y, map.EnemyColor); // 스테이지별 색 (MapData)
    }

    public void ClearEnemyAttack(List<Vector2Int> tiles) // 적 공격 칸 원래 색으로 (그 사이 다른 색 칠해졌으면 안 건드림)
    {
        if (tileFill == null)
            return;

        foreach (Vector2Int tile in tiles)
        {
            if (tile.x < 0 || tile.x >= map.Width || tile.y < 0 || tile.y >= map.Height)
                continue;

            if (tileFill[tile.x, tile.y] != null && tileFill[tile.x, tile.y].color == map.EnemyColor)
                tileFill[tile.x, tile.y].color = originalTileColors[tile.x, tile.y];
        }
    }

    public void PaintEnemyMove(int x, int y) // 적이 이동할 칸 칠하기
    {
        Paint(x, y, map.EnemyColor); // 스테이지별 색 (MapData)
    }

    public void ClearEnemyMove(int x, int y) // 적 이동 칸 원래 색으로 (그 사이 다른 색 칠해졌으면 안 건드림)
    {
        if (tileFill == null)
            return;

        if (x < 0 || x >= map.Width || y < 0 || y >= map.Height)
            return;

        if (tileFill[x, y] != null && tileFill[x, y].color == map.EnemyColor)
            tileFill[x, y].color = originalTileColors[x, y];
    }

    private void ResetPreviewColors()
    {
        if (tileFill == null)
            return;

        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                if (tileFill[x, y] != null)
                    tileFill[x, y].color = originalTileColors[x, y];
            }
        }
    }
}
