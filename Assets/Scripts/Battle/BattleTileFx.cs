using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 전투 판 칸 손맛 (Battle.Start에서 저절로 붙음, 숫자는 JuiceSettings = 테스트 창 '연출' 탭)
//  - 마우스 올린 칸: 흰 테두리 + 살짝 밝게 (갈 수 있는 칸은 진하게, 못 가는 칸은 연하게). 칸 바뀌면 톡
//  - 클릭한 칸: 흰 테두리가 퍼지면서 사라짐
//  - 못 가는 칸 클릭: 빨갛게 깜빡 + "갈 수 없는 칸이에요"
public class BattleTileFx : MonoBehaviour
{
    Battle battle;
    Map map;
    BattlePreview preview;

    SpriteRenderer hover;
    Vector2Int hoverTile = new Vector2Int(-1, -1);
    float hoverPop; // 칸 바뀔 때 톡 (0 → 보통)

    Sprite frameSprite;

    public void Setup(Battle owner, Map battleMap, BattlePreview battlePreview)
    {
        battle = owner;
        map = battleMap;
        preview = battlePreview;

        frameSprite = MakeFrame();

        GameObject hoverObject = new GameObject("TileHover");
        hoverObject.transform.SetParent(transform);
        hover = hoverObject.AddComponent<SpriteRenderer>();
        hover.sprite = frameSprite;
        hover.sortingOrder = 2; // 칸 위, 오브젝트(3)·적(6)·플레이어(7) 아래
        hover.enabled = false;
    }

    void Update()
    {
        if (hover == null)
            return;

        Vector2Int tile;
        bool onTile = TryMouseTile(out tile);
        bool show = onTile && IsPlayerChoosing();

        hover.enabled = show;

        if (!show)
        {
            hoverTile = new Vector2Int(-1, -1);
            return;
        }

        if (tile != hoverTile) // 다른 칸으로 옮김 → 톡
        {
            hoverTile = tile;
            hoverPop = 0.15f;

            if (map.TryGetTileWorldPosition(tile.x, tile.y, out Vector3 position))
                hover.transform.position = new Vector3(position.x, position.y, position.z - 0.01f);
        }

        // 갈 수 있는 칸(이동 고르는 중)이면 진하게, 아니면 연하게
        float alpha = JuiceSettings.hoverAlpha;

        if (battle.CurrentStep == Battle.Battle_Step.SelectDirection && !preview.CanMoveTo(tile.x, tile.y))
            alpha = JuiceSettings.hoverDimAlpha;

        hover.color = new Color(1f, 1f, 1f, alpha);

        hoverPop = Mathf.MoveTowards(hoverPop, 0f, Time.unscaledDeltaTime);
        float size = 1f + hoverPop;
        hover.transform.localScale = new Vector3(map.TileWidthSize * size, map.TileHeightSize * size, 1f);
    }

    bool IsPlayerChoosing() // 플레이어가 칸을 고르는 때만 보여줌
    {
        Battle.Battle_Step step = battle.CurrentStep;

        if (battle.Items != null && battle.Items.IsTargeting)
            return true;

        return step == Battle.Battle_Step.SelectAction ||
               step == Battle.Battle_Step.SelectDirection ||
               step == Battle.Battle_Step.SelectAttack;
    }

    bool TryMouseTile(out Vector2Int tile)
    {
        tile = new Vector2Int(-1, -1);

        if (Mouse.current == null || preview.MainCamera == null)
            return false;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) // 버튼 위면 안 보여줌
            return false;

        Ray ray = preview.MainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, preview.TileLayer);

        if (hit.collider == null || !map.TryGetTileCoordinate(hit.collider, out int x, out int y))
            return false;

        tile = new Vector2Int(x, y);
        return true;
    }

    // ===== 클릭 =====

    public void ClickOk(int x, int y) // 제대로 누름: 흰 테두리 퍼짐
    {
        StartCoroutine(Ring(x, y, Color.white, JuiceSettings.clickRingSize, JuiceSettings.clickRingTime));
    }

    public void ClickBad(int x, int y) // 못 가는 칸: 빨갛게 깜빡
    {
        StartCoroutine(Ring(x, y, new Color(1f, 0.25f, 0.25f), 1f, JuiceSettings.badClickTime));
    }

    IEnumerator Ring(int x, int y, Color color, float endSize, float time)
    {
        if (!map.TryGetTileWorldPosition(x, y, out Vector3 position))
            yield break;

        GameObject ring = new GameObject("ClickRing");
        ring.transform.SetParent(transform);
        ring.transform.position = new Vector3(position.x, position.y, position.z - 0.02f);

        SpriteRenderer renderer = ring.AddComponent<SpriteRenderer>();
        renderer.sprite = frameSprite;
        renderer.sortingOrder = 8; // 캐릭터 위

        float now = 0f;

        while (now < time)
        {
            now += Time.unscaledDeltaTime;
            float rate = now / time;
            float size = Mathf.Lerp(1f, endSize, rate);
            ring.transform.localScale = new Vector3(map.TileWidthSize * size, map.TileHeightSize * size, 1f);
            renderer.color = new Color(color.r, color.g, color.b, 1f - rate);
            yield return null;
        }

        Destroy(ring);
    }

    // 흰 테두리(굵게) + 안쪽 반투명 네모 (1 x 1 크기)
    Sprite MakeFrame()
    {
        int size = 32;
        Texture2D texture = new Texture2D(size, size);

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                bool border = x < 3 || y < 3 || x >= size - 3 || y >= size - 3;
                texture.SetPixel(x, y, border ? Color.white : new Color(1f, 1f, 1f, 0.5f));
            }
        }

        texture.filterMode = FilterMode.Point;
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
