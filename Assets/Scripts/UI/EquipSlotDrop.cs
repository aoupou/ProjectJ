// Unity의 OnDrop 이벤트에서 받은 아이템을 Inventory에 장착하고 해제 버튼으로 칸을 비운다.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 준비화면 위쪽 장착 칸(ItemSlot1~3)에 붙임 - 아이콘이 떨어지면 장착
public class EquipSlotDrop : MonoBehaviour, IDropHandler
{
    [SerializeField] private int slotIndex;  // 몇 번째 칸인지 (0, 1, 2)
    [SerializeField] private Image slotIcon; // 칸 안에 보여줄 아이콘 (자식 ItemIcon)

    private ItemHover hover; // 마우스 올리면 아이콘 회색 + 툴팁

    private void Start()
    {
        hover = gameObject.AddComponent<ItemHover>();
        hover.targetImage = slotIcon;

        ShowSlot();
    }

    public void OnDrop(PointerEventData eventData) // 이 칸 위에서 드래그를 놓았을 때
    {
        ReadyItemDrag drag = eventData.pointerDrag.GetComponent<ReadyItemDrag>();
        GameSound.Play("Paper"); // 장착 칸에 놓는 소리

        if (drag == null) // 아이템 아이콘이 아니면 무시
        {
            return;
        }

        // 다른 칸에 이미 끼워진 아이템이면 안 바꿈 (중복 막기)
        for (int i = 0; i < Inventory.equipSlots.Length; i++)
        {
            if (i != slotIndex && Inventory.equipSlots[i] == drag.itemKey)
            {
                UiJuice.Toast("이미 " + (i + 1) + "번 칸에 장착한 아이템이에요");
                UiJuice.Shake(transform);
                return;
            }
        }

        if (Inventory.ItemCount(drag.itemKey) == 0) // 개수가 0이면 못 낌
        {
            UiJuice.Toast("가지고 있는 아이템이 없어요");
            return;
        }

        if (Inventory.equipSlots[slotIndex] == drag.itemKey) // 같은 칸에 같은 아이템
        {
            return;
        }

        // 이 칸에 다른 아이템이 있으면 빼고 새 아이템으로 바꿔 끼우기
        if (Inventory.equipSlots[slotIndex] != null)
        {
            Inventory.DequipItem(slotIndex);
        }

        Inventory.EquipItem(drag.itemKey, slotIndex);

        ShowSlot();
        UiJuice.Punch(slotIcon); // 끼우면 톡
    }

    public void Unequip() // 칸 버튼 OnClick에 연결 - 누르면 빼기
    {
        Inventory.DequipItem(slotIndex);

        ShowSlot();
    }

    public void ShowSlot() // 지금 칸에 낀 아이템대로 아이콘 보여주기 (테스트 창에서도 부름)
    {
        string key = Inventory.equipSlots[slotIndex];

        if (hover != null)
        {
            hover.Leave();
            hover.itemKey = key; // 빈 칸이면 null → 툴팁 안 뜸
        }

        if (key == null) // 빈 칸
        {
            slotIcon.gameObject.SetActive(false);
        }
        else
        {
            slotIcon.sprite = ItemDatabase.Get(key).icon;
            slotIcon.gameObject.SetActive(true);
        }
    }
}
