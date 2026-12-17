// 전투 슬롯 클릭을 ItemManager에 넘긴다. SlotsChanged 이벤트가 오면 사용 가능한 슬롯을 다시 표시한다.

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
    private void OnEnable()
    {
        if (itemManager == null)
            return;

        itemManager.SlotsChanged += RefreshSlots;
        itemManager.TargetingChanged += RefreshGuide;
        RefreshSlots();
    }

    private void OnDisable()
    {
        if (itemManager == null)
            return;

        itemManager.SlotsChanged -= RefreshSlots;
        itemManager.TargetingChanged -= RefreshGuide;
    }

    private void RefreshGuide()
    {
        if (targetGuide == null)
            return;

        ItemData item = itemManager.TargetingItem;
        targetGuide.SetActive(item != null);
        if (item != null && targetGuideText != null)
            targetGuideText.text = GuideMessage(item.effectType);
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
            return "포스트잇을 설치할 빈 칸을 선택하세요" + CancelHint;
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

        itemManager.ItemUse(slotIndex);
    }

    private ItemHoverTint SlotHover(int slot) // 아이템 칸(아이콘 부모)에 붙은 ItemHoverTint
    {
        return itemIcons[slot].transform.parent.GetComponent<ItemHoverTint>();
    }

    private void RefreshSlots()
    {
        for (int slot = 0; slot < itemIcons.Length; slot++)
        {
            GameObject icon = itemIcons[slot];
            if (icon == null)
                continue;

            ItemData item = itemManager.GetSlotItem(slot);
            Image image = icon.GetComponent<Image>();
            if (item != null && image != null)
                image.sprite = item.icon;
            icon.SetActive(item != null);

            // 포인터는 부모 칸이 받고 색은 자식 아이콘에 적용한다.
            ItemHoverTint hover = SlotHover(slot);

            if (hover == null)
                hover = icon.transform.parent.gameObject.AddComponent<ItemHoverTint>();

            hover.itemKey = item != null ? item.name : null;
            if (image != null)
            {
                image.color = Color.white;
                hover.CaptureInitialColor(image);
                hover.changeColor = true;
                if (hover.IsHovered)
                    image.color = ItemHoverTint.HoverTint;
            }
        }
        RefreshGuide();
    }
}
