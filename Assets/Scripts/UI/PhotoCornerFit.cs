using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 포토코너(PhotoConer.png)를 새 폴라로이드 아이템 그림에 딱 맞게 씌움 (씬 수정 없음)
// 씬에 있던 코너 그림은 씬마다 크기·비율이 달라서 어긋남 → 투명하게 하고 (마우스는 그대로 받음)
// 아이템 그림 아래에 자식으로 코너를 새로 만듦 → 아이템 그림 따라 같이 움직이고 같이 꺼짐
// 아이템 칸이 비면(아이템 그림 꺼지면) 원래 코너를 다시 보여줌
public class PhotoCornerFit : MonoBehaviour
{
    // 아이템 그림: 1000x1000 중 x 183, y 135(아래 기준)부터 675x735 잘라 씀
    // 새 폴라로이드는 그 안에서 위아래가 짧아짐: 잘린 칸 아래에서 40 ~ 695 (높이 655)
    // 코너 그림(1000x1000)은 옛 폴라로이드(아래 기준 y 136 ~ 869) 모서리에 맞게 그려져 있음
    // → 코너 그림의 옛 폴라로이드 칸이 새 폴라로이드 칸에 오게 위아래만 줄여서 맞춤
    const float CutX = 183f;
    const float CutWidth = 675f;
    const float CutHeight = 735f;
    const float Full = 1000f;
    const float OldBottom = 136f;  // 코너 그림 기준 옛 폴라로이드 아래
    const float OldHeight = 733f;
    const float NewBottom = 40f;   // 잘린 칸 기준 새 폴라로이드 아래
    const float NewHeight = 655f;

    List<Image> oldCorners = new List<Image>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        FitAll();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FitAll();
    }

    static void FitAll()
    {
        Image[] images = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<Image> corners = new List<Image>();
        List<Image> icons = new List<Image>();

        foreach (Image image in images)
        {
            if (image.sprite == null)
                continue;

            if (image.sprite.name.Contains("PhotoConer"))
                corners.Add(image);
            else if (IsItemIcon(image.sprite))
                icons.Add(image);
        }

        foreach (Image icon in icons)
        {
            if (icon.GetComponent<PhotoCornerFit>() != null)
                continue;

            // 이 아이템 그림 가운데를 덮는 코너들 (그림 넓이 4배 이하만)
            List<Image> covering = new List<Image>();

            foreach (Image corner in corners)
            {
                if (Covers(corner.rectTransform, icon.rectTransform))
                    covering.Add(corner);
            }

            if (covering.Count == 0) // 코너 없던 아이템 그림은 그대로
                continue;

            PhotoCornerFit fit = icon.gameObject.AddComponent<PhotoCornerFit>();
            fit.oldCorners = covering;
            fit.MakeCorner(covering[0].sprite);

            if (icon.gameObject.activeInHierarchy)
                fit.HideOld(true);
        }
    }

    static bool IsItemIcon(Sprite sprite)
    {
        foreach (ItemData item in ItemDatabase.All)
        {
            if (item.icon == sprite)
                return true;
        }

        return false;
    }

    static bool Covers(RectTransform corner, RectTransform icon)
    {
        Vector3[] points = new Vector3[4];
        icon.GetWorldCorners(points);
        Vector3 center = (points[0] + points[2]) / 2f;
        float iconArea = Mathf.Abs((points[2].x - points[0].x) * (points[2].y - points[0].y));

        corner.GetWorldCorners(points);
        float cornerArea = Mathf.Abs((points[2].x - points[0].x) * (points[2].y - points[0].y));

        bool inside = center.x >= points[0].x && center.x <= points[2].x && center.y >= points[0].y && center.y <= points[2].y;
        return inside && cornerArea <= iconArea * 4f;
    }

    void MakeCorner(Sprite cornerSprite)
    {
        GameObject cornerObject = new GameObject("FitPhotoCorner", typeof(RectTransform));
        cornerObject.transform.SetParent(transform, false);

        // 아이템 그림 칸 = 1000x1000 중 잘린 부분 → 코너는 1000x1000 전체가 되게 늘림
        RectTransform rect = cornerObject.GetComponent<RectTransform>();
        float rate = NewHeight / OldHeight;
        float bottom = NewBottom - OldBottom * rate;       // 코너 그림 맨 아래가 올 곳 (잘린 칸 기준)
        float top = NewBottom + (Full - OldBottom) * rate; // 코너 그림 맨 위가 올 곳
        rect.anchorMin = new Vector2(-CutX / CutWidth, bottom / CutHeight);
        rect.anchorMax = new Vector2((Full - CutX) / CutWidth, top / CutHeight);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = cornerObject.AddComponent<Image>();
        image.sprite = cornerSprite;
        image.raycastTarget = false; // 마우스는 원래 칸·버튼이 받음
    }

    void OnEnable()
    {
        HideOld(true);
    }

    void OnDisable() // 아이템 칸 비면 원래 코너 다시 보이게
    {
        HideOld(false);
    }

    void HideOld(bool hide)
    {
        foreach (Image corner in oldCorners)
        {
            if (corner == null)
                continue;

            Color color = corner.color;
            color.a = hide ? 0f : 1f;
            corner.color = color;
        }
    }
}
