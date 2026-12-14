using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 상점에서 아직 해금 안 된 아이템은 안 보이게 (씬은 안 건드림)
// 해금: unlockStage가 1 이하거나, Stg{unlockStage}를 깼으면
// 아이템 그림(Items/Item n)을 끄고, 그 위를 덮은 사진 모서리 버튼(누르면 상세창)도 끔
// 칸 순서도 해금 스테이지 순으로 앞에서부터 채움 (빈칸 없이)
public static class ShopLockedHide
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        HideLocked(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HideLocked(scene);
    }

    public static bool IsUnlocked(ItemData item)
    {
        return item.unlockStage <= 1 || GameSession.IsStageCleared("Stg" + item.unlockStage);
    }

    static void HideLocked(Scene scene)
    {
        if (scene.name != "shop")
        {
            return;
        }

        Image[] images = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        // 1. 상점 아이템 그림 + 그 위 버튼 모으기
        List<Image> itemImages = new List<Image>();
        List<ItemData> itemDatas = new List<ItemData>();
        List<List<Button>> covers = new List<List<Button>>();

        foreach (Image image in images)
        {
            if (image.sprite == null || image.gameObject.scene != scene)
            {
                continue;
            }

            // 상세창 아이콘은 빼고
            if (image.GetComponentInParent<StoreItemUi>(true) != null)
            {
                continue;
            }

            ItemData item = FindItem(image.sprite);

            if (item == null)
            {
                continue;
            }

            itemImages.Add(image);
            itemDatas.Add(item);
            covers.Add(CoverButtons(image, buttons, scene));
        }

        // 2. 칸 자리 (위 줄 왼쪽부터)
        List<Vector2> slots = new List<Vector2>();

        foreach (Image image in itemImages)
        {
            slots.Add(image.rectTransform.anchoredPosition);
        }

        slots.Sort(CompareSlot);

        // 3. 해금 스테이지 순서로 아이템 줄 세우기
        List<int> order = new List<int>();

        for (int i = 0; i < itemImages.Count; i++)
        {
            order.Add(i);
        }

        order.Sort((a, b) => CompareItems(itemDatas[a], itemDatas[b]));

        // 4. 앞 칸부터 채움 (그림 위 버튼도 같이 옮김), 해금 안 된 건 끔
        for (int n = 0; n < order.Count; n++)
        {
            int i = order[n];
            RectTransform imageRect = itemImages[i].rectTransform;
            Vector2 move = slots[n] - imageRect.anchoredPosition;

            imageRect.anchoredPosition += move;

            foreach (Button cover in covers[i])
            {
                cover.GetComponent<RectTransform>().anchoredPosition += move;
            }

            if (!IsUnlocked(itemDatas[i]))
            {
                itemImages[i].gameObject.SetActive(false);

                foreach (Button cover in covers[i])
                {
                    cover.gameObject.SetActive(false);
                }
            }
        }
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

    static int CompareSlot(Vector2 a, Vector2 b) // 위 줄 먼저, 같은 줄이면 왼쪽 먼저
    {
        if (Mathf.Abs(a.y - b.y) > 10f)
        {
            return b.y.CompareTo(a.y);
        }

        return a.x.CompareTo(b.x);
    }

    static List<Button> CoverButtons(Image image, Button[] buttons, Scene scene) // 그림 가운데를 덮고 있는 작은 버튼(사진 모서리)
    {
        List<Button> result = new List<Button>();

        Vector3[] corners = new Vector3[4];
        image.rectTransform.GetWorldCorners(corners);
        Vector3 center = (corners[0] + corners[2]) / 2f;
        float imageArea = Area(corners);

        foreach (Button button in buttons)
        {
            if (button.gameObject.scene != scene || button.gameObject == image.gameObject)
            {
                continue;
            }

            RectTransform rect = button.GetComponent<RectTransform>();
            rect.GetWorldCorners(corners);

            bool inside = center.x >= corners[0].x && center.x <= corners[2].x && center.y >= corners[0].y && center.y <= corners[2].y;

            if (inside && Area(corners) <= imageArea * 4f) // 큰 건 배경 버튼
            {
                result.Add(button);
            }
        }

        return result;
    }

    static float Area(Vector3[] corners)
    {
        return Mathf.Abs((corners[2].x - corners[0].x) * (corners[2].y - corners[0].y));
    }

    static ItemData FindItem(Sprite sprite)
    {
        foreach (ItemData item in ItemDatabase.All)
        {
            if (item.icon == sprite)
            {
                return item;
            }
        }

        return null;
    }
}
