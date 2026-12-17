// 씬 열릴 때마다 아이템 그림 찾아서 ItemHoverTint 붙임

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 씬이 열릴 때마다 아이템 그림(ItemData.icon)을 쓰는 UI 이미지를 찾아서 ItemHoverTint를 붙임
// → 상점 목록처럼 따로 코드가 없는 화면도 마우스 올리면 회색 + 툴팁
// (전투 칸, 준비화면은 각 스크립트가 직접 붙여서 여기선 건너뜀)
public static class ItemHoverAuto
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Start()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachAll(); // 처음 열린 씬
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachAll();
    }

    static void AttachAll()
    {
        Image[] images = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        // 버튼 목록은 한 번만 찾음
        Button[] buttons = null;
        ItemIconLayout layout = new ItemIconLayout();
        foreach (Image image in images)
        {
            // ReadyItemDrag owns the hover tint for inventory icons.
            if (image.GetComponent<ReadyItemDrag>() != null)
            {
                continue;
            }

            if (image.sprite == null)
            {
                continue;
            }

            ItemData item = ItemDatabase.FindByIcon(image.sprite);

            if (item == null)
            {
                continue;
            }

            // 상점 상세 창 아이콘은 눌린 아이템에 따라 그림이 바뀌어서 뺌
            if (image.GetComponentInParent<StoreItemUi>(true) != null)
            {
                continue;
            }

            // 장착 칸은 EquipSlotDrop이 직접 붙임
            if (image.GetComponentInParent<EquipSlotDrop>(true) != null)
            {
                continue;
            }

            // 마우스를 받는 오브젝트에 붙임: 그림이 마우스를 안 받으면 부모 버튼에
            GameObject owner = image.gameObject;

            // 상점처럼 그림 위에 다른 버튼(사진 모서리)이 덮여 있으면 그 버튼에 붙임
            if (buttons == null)
            {
                buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            }
            Button cover = CoverButton(image, buttons, layout);

            if (cover != null)
            {
                owner = cover.gameObject;
            }
            else if (!image.raycastTarget)
            {
                Selectable button = image.GetComponentInParent<Selectable>(true);

                if (button != null)
                {
                    owner = button.gameObject;
                }
            }

            if (owner.GetComponent<ItemHoverTint>() != null) // 이미 붙어 있음 (전투, 준비화면)
            {
                continue;
            }

            ItemHoverTint hover = owner.AddComponent<ItemHoverTint>();
            hover.itemKey = item.name;
            hover.targetImage = image;

            if (image.gameObject.scene.name == "shop") // 상점은 상세창이 있어서 툴팁 없이 회색만
            {
                hover.itemKey = null;
            }
        }
    }

    // 그림 가운데를 덮고 있는 버튼 중 제일 작은 것 (그림의 4배보다 크면 배경 버튼이라 뺌)
    static Button CoverButton(Image image, Button[] buttons, ItemIconLayout layout)
    {
        layout.MeasureIcon(image.rectTransform);

        Button best = null;
        float bestArea = 0f;

        foreach (Button button in buttons)
        {
            if (button.gameObject.scene != image.gameObject.scene)
            {
                continue;
            }

            if (button.GetComponent<ItemHoverTint>() != null) // 이미 다른 아이템 차지
            {
                continue;
            }

            if (button.gameObject == image.gameObject) // 그림 자기 버튼은 위에 덮인 코너가 마우스를 먹어서 뺌 (딸기 사탕)
            {
                continue;
            }

            RectTransform rect = button.GetComponent<RectTransform>();

            if (rect == null)
            {
                continue;
            }

            if (!layout.CoversIcon(rect, out float area))
            {
                continue;
            }

            if (best == null || area < bestArea)
            {
                best = button;
                bestArea = area;
            }
        }

        return best;
    }
}
