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

    private float messageTimer; // 잠깐 띄우는 메시지 남은 시간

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

        GraySlots();

        ItemData item = itemManager.TargetingItem;

        if (item != null) // 칸 고르는 중이면 안내 띄우기
        {
            targetGuide.SetActive(true);
            targetGuideText.text = GuideMessage(item.effectType) + "\n<size=60%>우클릭: 취소</size>";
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

            Image image = itemIcons[slot].GetComponent<Image>();

            if (itemManager.CanUse(item))
            {
                image.color = Color.white;
            }
            else
            {
                image.color = Color.gray;
            }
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
