// 상점에서 아직 안 풀린 상품 숨김 (버튼도 같이)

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

        ItemIconLayout layout = new ItemIconLayout();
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

            ItemData item = ItemDatabase.FindByIcon(image.sprite);

            if (item == null)
            {
                continue;
            }

            itemImages.Add(image);
            itemDatas.Add(item);
            covers.Add(CoverButtons(image, buttons, layout));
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

        // 앞에서부터 하나씩 보면서 자리 바꾸기 (해금 스테이지 → 이름 순)
        for (int i = 0; i < order.Count; i++)
        {
            for (int j = i + 1; j < order.Count; j++)
            {
                if (ItemIconLayout.CompareItems(itemDatas[order[j]], itemDatas[order[i]]) < 0)
                {
                    int temp = order[i];
                    order[i] = order[j];
                    order[j] = temp;
                }
            }
        }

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

            if (!GameSession.IsItemUnlocked(itemDatas[i]))
            {
                itemImages[i].gameObject.SetActive(false);

                foreach (Button cover in covers[i])
                {
                    cover.gameObject.SetActive(false);
                }
            }
        }
    }

    static int CompareSlot(Vector2 a, Vector2 b)
    {
        return ItemIconLayout.CompareSlots(a, b, 10f);
    }

    // 잠긴 상품 위에 있는 버튼 다 숨겨야 안 눌림
    static List<Button> CoverButtons(Image image, Button[] buttons, ItemIconLayout layout)
    {
        List<Button> result = new List<Button>();
        layout.MeasureIcon(image.rectTransform);
        foreach (Button button in buttons)
        {
            if (button.gameObject.scene != image.gameObject.scene || button.gameObject == image.gameObject)
            {
                continue;
            }

            float coverArea;
            if (layout.CoversIcon(button.GetComponent<RectTransform>(), out coverArea))
            {
                result.Add(button);
            }
        }
        return result;
    }
}
