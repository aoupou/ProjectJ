using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleItemUi : MonoBehaviour
{
    [SerializeField] private ItemManager itemManager;
    [SerializeField] private GameObject[] itemIcons;

    [Header("칸 고르는 아이템 안내")]
    [SerializeField] private GameObject targetGuide;  // 안내 패널 (처음엔 꺼둠)
    [SerializeField] private TMP_Text targetGuideText; // 안내 문구

    private const string CancelHint = "\n<size=60%>우클릭: 취소</size>";
    private Image[] slotImages;
    private ItemHover[] slotHovers;
    private float messageTimer; // 잠깐 띄우는 메시지 남은 시간

    private void OnEnable()
    {
        if (itemManager == null)
            return;

        slotImages = new Image[itemIcons.Length];
        slotHovers = new ItemHover[itemIcons.Length];
        itemManager.SlotsChanged += RefreshSlots;
        RefreshSlots();
    }

    private void OnDisable()
    {
        if (itemManager != null)
            itemManager.SlotsChanged -= RefreshSlots;
    }

    private void Update()
    {
        if (itemManager == null || targetGuide == null)
        {
            return;
        }

        GraySlots();

        ItemData item = itemManager.TargetingItem;

        if (item != null) // 칸 고르는 중이면 안내 띄우기
        {
            targetGuide.SetActive(true);
            string message = GuideMessage(item.effectType);
            if (targetGuideText.text != message)
                targetGuideText.text = message;
            return;
        }

        if (messageTimer > 0) // 잠깐 띄우는 메시지가 남아 있으면 유지
        {
            messageTimer -= Time.deltaTime;
            targetGuide.SetActive(true);
            return;
        }

        targetGuide.SetActive(false);
    }

    private void GraySlots() // 지금 못 쓰는 아이템 칸은 회색으로
    {
        for (int slot = 0; slot < itemIcons.Length; slot++)
        {
            ItemData item = itemManager.GetSlotItem(slot);

            if (item == null || itemIcons[slot] == null)
            {
                continue;
            }

            Image image = slotImages[slot];
            if (image == null)
                continue;
            Color color = Color.white;

            if (!itemManager.CanUse(item))
            {
                color = Color.gray;
            }

            // 마우스 올라가 있으면 살짝 더 회색 (툴팁은 ItemHover가 띄움)
            ItemHover hover = slotHovers[slot];

            if (hover != null && hover.IsHovered)
            {
                color = color * ItemHover.HoverTint;
            }

            image.color = color;
        }
    }

    private void ShowMessage(string message) // 위 안내 칸에 1.5초 동안 메시지
    {
        targetGuideText.text = message;
        messageTimer = 1.5f;
    }

    private string GuideMessage(ItemEffectType type) // 아이템마다 안내 문구
    {
        if (type == ItemEffectType.PaperPlane)
        {
            return "이동할 칸을 선택하세요" + CancelHint;
        }
        else if (type == ItemEffectType.Eraser)
        {
            return "적을 옮길 칸을 선택하세요" + CancelHint;
        }
        else if (type == ItemEffectType.Sharpener)
        {
            return "함정을 설치할 칸을 선택하세요" + CancelHint;
        }
        else if (type == ItemEffectType.PostIt)
        {
            return "복구할 칸을 선택하세요" + CancelHint;
        }
        else
        {
            return "칸을 선택하세요" + CancelHint;
        }
    }

    public void ClickItem(int slotIndex)
    {
        if (itemManager == null)
        {
            return;
        }

        ItemData item = itemManager.GetSlotItem(slotIndex);

        if (item != null && !itemManager.CanUse(item)) // 못 쓰는 아이템을 눌렀을 때
        {
            ShowMessage("복구할 칸이 없어요");
            return;
        }

        itemManager.ItemUse(slotIndex);
    }

    private ItemHover SlotHover(int slot) // 아이템 칸(아이콘 부모)에 붙은 ItemHover
    {
        return itemIcons[slot].transform.parent.GetComponent<ItemHover>();
    }

    private void RefreshSlots()
    {
        for (int slot = 0; slot < itemIcons.Length; slot++)
        {
            GameObject icon = itemIcons[slot];
            if (icon == null)
                continue;

            ItemData item = itemManager.GetSlotItem(slot);
            slotImages[slot] = icon.GetComponent<Image>();
            if (item != null && slotImages[slot] != null)
                slotImages[slot].sprite = item.icon;
            icon.SetActive(item != null);

            // 마우스 올리면 툴팁 (색은 GraySlots에서 같이 정함)
            // 아이콘 위에 PhotoConer 그림이 덮여 있어서 마우스는 부모 칸(ItemSlot)에 붙임
            ItemHover hover = SlotHover(slot);

            if (hover == null)
            {
                hover = icon.transform.parent.gameObject.AddComponent<ItemHover>();
                hover.changeColor = false;
            }

            slotHovers[slot] = hover;

            if (item != null)
                hover.itemKey = item.name;
            else
                hover.itemKey = null;
        }
    }
}
