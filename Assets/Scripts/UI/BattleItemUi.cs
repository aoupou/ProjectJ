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

    private void OnEnable()
    {
        if (itemManager == null)
            return;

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

        ItemData item = itemManager.TargetingItem;

        if (item == null) // 칸 고르는 중이 아니면 안내 끄기
        {
            targetGuide.SetActive(false);
            return;
        }

        targetGuide.SetActive(true);
        targetGuideText.text = GuideMessage(item.effectType) + "\n<size=60%>우클릭: 취소</size>";
    }

    private string GuideMessage(ItemEffectType type) // 아이템마다 안내 문구
    {
        if (type == ItemEffectType.PaperPlane)
        {
            return "이동할 칸을 선택하세요";
        }
        else if (type == ItemEffectType.Eraser)
        {
            return "적을 옮길 칸을 선택하세요";
        }
        else if (type == ItemEffectType.Sharpener)
        {
            return "함정을 설치할 칸을 선택하세요";
        }
        else if (type == ItemEffectType.PostIt)
        {
            return "복구할 칸을 선택하세요";
        }
        else
        {
            return "칸을 선택하세요";
        }
    }

    public void ClickItem(int slotIndex)
    {
        if (itemManager != null)
            itemManager.ItemUse(slotIndex);
    }

    private void RefreshSlots()
    {
        for (int slot = 0; slot < itemIcons.Length; slot++)
        {
            GameObject icon = itemIcons[slot];
            if (icon == null)
                continue;

            ItemData item = itemManager.GetSlotItem(slot);
            if (item != null && icon.TryGetComponent(out Image image))
                image.sprite = item.icon;
            icon.SetActive(item != null);
        }
    }
}
