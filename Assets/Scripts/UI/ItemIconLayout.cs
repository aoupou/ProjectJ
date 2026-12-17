// 상점, 준비 화면, 툴팁에서 아이템 칸을 정렬하고 아이콘을 덮는 버튼과 장식을 찾을 때 쓰는 공통 계산이다.

using UnityEngine;

internal sealed class ItemIconLayout
{
    private readonly Vector3[] corners = new Vector3[4];
    private Vector3 iconCenter;
    private float iconArea;

    // 같은 아이콘을 여러 버튼과 비교하기 전에 한 번만 측정한다.
    public void MeasureIcon(RectTransform icon)
    {
        icon.GetWorldCorners(corners);
        iconCenter = (corners[0] + corners[2]) / 2f;
        iconArea = Area();
    }

    // 가운데를 덮어도 아이콘의 네 배보다 크면 배경으로 본다.
    public bool CoversIcon(RectTransform candidate, out float area)
    {
        candidate.GetWorldCorners(corners);
        area = Area();
        return area <= iconArea * 4f &&
               iconCenter.x >= corners[0].x && iconCenter.x <= corners[2].x &&
               iconCenter.y >= corners[0].y && iconCenter.y <= corners[2].y;
    }

    private float Area()
    {
        return Mathf.Abs((corners[2].x - corners[0].x) * (corners[2].y - corners[0].y));
    }

    // 위쪽 줄부터 정렬한다. 같은 줄로 보는 높이 차이는 화면마다 다르다.
    public static int CompareSlots(Vector2 a, Vector2 b, float rowTolerance)
    {
        if (Mathf.Abs(a.y - b.y) > rowTolerance)
            return b.y.CompareTo(a.y);

        return a.x.CompareTo(b.x);
    }

    // 아이템 순서 (상점, 인벤 같이 씀): 해금 스테이지 → 같으면 에셋 이름 순
    public static int CompareItems(ItemData a, ItemData b)
    {
        int stage = a.unlockStage.CompareTo(b.unlockStage);

        if (stage != 0)
        {
            return stage;
        }

        return string.Compare(a.name, b.name, System.StringComparison.Ordinal);
    }
}
