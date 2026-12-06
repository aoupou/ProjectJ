using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 씬이 열릴 때마다 아이템 그림(ItemData.icon)을 쓰는 UI 이미지를 찾아서 ItemHover를 붙임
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

        foreach (Image image in images)
        {
            if (image.sprite == null)
                continue;

            ItemData item = FindItem(image.sprite);

            if (item == null)
                continue;

            // 상점 상세 창 아이콘은 눌린 아이템에 따라 그림이 바뀌어서 뺌
            if (image.GetComponentInParent<StoreItemUi>(true) != null)
                continue;

            // 장착 칸은 EquipSlotDrop이 직접 붙임
            if (image.GetComponentInParent<EquipSlotDrop>(true) != null)
                continue;

            // 마우스를 받는 오브젝트에 붙임: 그림이 마우스를 안 받으면 부모 버튼에
            GameObject owner = image.gameObject;

            if (!image.raycastTarget)
            {
                Selectable button = image.GetComponentInParent<Selectable>(true);

                if (button != null)
                    owner = button.gameObject;
            }

            if (owner.GetComponent<ItemHover>() != null) // 이미 붙어 있음 (전투, 준비화면)
                continue;

            ItemHover hover = owner.AddComponent<ItemHover>();
            hover.itemKey = item.name;
            hover.targetImage = image;
        }
    }

    static ItemData FindItem(Sprite sprite)
    {
        foreach (ItemData item in ItemDatabase.All)
        {
            if (item.icon == sprite)
                return item;
        }

        return null;
    }
}
