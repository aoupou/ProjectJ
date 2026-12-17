// 포인터가 아이템에 들어오거나 나갈 때 색상을 바꾸고 ItemTooltip에 표시와 숨김을 요청한다.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 아이템 아이콘에 마우스 올리면: 살짝 회색 + 마우스 옆에 툴팁
// BattleItemUi, ReadyItemDrag, EquipSlotDrop이 코드로 붙임 (씬 수정 없음)
public class ItemHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string itemKey;       // 어떤 아이템인지 (비어 있으면 툴팁 안 띄움)
    public Image targetImage;    // 회색으로 바꿀 그림 (없으면 이 오브젝트의 Image)
    public bool changeColor = true; // 다른 컴포넌트가 색상을 직접 관리하면 끈다.

    public static readonly Color HoverTint = new Color(0.75f, 0.75f, 0.75f, 1f); // 원래 색에 곱하는 회색

    public bool IsHovered { get; private set; }

    Color normalColor;
    Color? initialColor;

    public void CaptureInitialColor(Image image)
    {
        targetImage = image;
        initialColor = image.color;
    }

    void Awake()
    {
        if (targetImage == null)
        {
            targetImage = GetComponent<Image>();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (eventData.dragging) // 끌고 다니는 중엔 안 띄움
        {
            return;
        }

        IsHovered = true;

        if (changeColor && targetImage != null)
        {
            normalColor = initialColor ?? targetImage.color;
            targetImage.color = normalColor * HoverTint;
        }

        if (!string.IsNullOrEmpty(itemKey))
        {
            ItemTooltip.Show(ItemDatabase.Get(itemKey));
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Leave();
    }

    void OnDisable() // 아이콘이 꺼지면 툴팁도 끔
    {
        Leave();
    }

    public void Leave()
    {
        if (!IsHovered)
        {
            return;
        }

        IsHovered = false;

        if (changeColor && targetImage != null)
        {
            targetImage.color = normalColor;
        }

        ItemTooltip.Hide();
    }
}
