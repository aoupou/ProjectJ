// 준비 화면 아이템 끌기 (놓는 건 EquipSlotDrop이 함)

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 준비화면 아래쪽 아이템 아이콘에 붙임 - 잡고 끌어서 장착 칸에 놓기
public class ReadyItemDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public string itemKey; // 이 아이콘이 어떤 아이템인지 (Candy, Bandage ...)
    [SerializeField] private GameObject[] dropAreas; // 끄는 동안 연회색으로 보여줄 장착 칸 표시

    private RectTransform imageRect;
    private Image uiImage;
    private Transform originalParent;
    private Vector2 originalPosition;

    private ItemHoverTint hover; // 마우스 올리면 회색 + 툴팁
    private Vector3 baseScale = Vector3.one; // 집기 전 크기

    private void Awake()
    {
        imageRect = GetComponent<RectTransform>();
        uiImage = GetComponent<Image>();

        hover = gameObject.AddComponent<ItemHoverTint>();
        hover.itemKey = itemKey;
        hover.CaptureInitialColor(uiImage);
    }

    public void OnBeginDrag(PointerEventData eventData) // 드래그 시작
    {
        hover.Leave(); // 끄는 동안은 툴팁·회색 끔
        SfxPlayer.Play("Paper"); // 종이 집는 소리

        // 끝나고 돌아갈 자리 기억
        originalParent = transform.parent;
        originalPosition = imageRect.anchoredPosition;
        baseScale = transform.localScale; // 부모 옮기기 전 크기 (부모마다 크기 기준이 달라서 옮기기 전에 잼)

        // 다른 UI보다 위에 그려지게 Canvas 맨 아래로 옮김
        transform.SetParent(transform.root);
        transform.SetAsLastSibling();

        // 끄는 동안 아이콘이 클릭을 먹으면 장착 칸이 OnDrop을 못 받음
        uiImage.raycastTarget = false;

        // 집으면 살짝 커짐 (옮긴 부모 기준 지금 크기의 1.15배)
        transform.localScale = transform.localScale * 1.15f;

        // 놓을 수 있는 장착 칸 보여주기
        foreach (GameObject area in dropAreas)
        {
            area.SetActive(true);
        }
    }

    public void OnDrag(PointerEventData eventData) // 드래그 중
    {
        imageRect.anchoredPosition += eventData.delta;

        // 끄는 방향으로 살짝 기울어짐 (빨리 끌수록 많이, 최대 15도)
        float tilt = Mathf.Clamp(-eventData.delta.x * 0.8f, -15f, 15f);
        float now = transform.localEulerAngles.z;

        if (now > 180f)
        {
            now -= 360f;
        }

        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(now, tilt, 0.3f));
    }

    public void OnEndDrag(PointerEventData eventData) // 드래그 종료
    {
        // 놓은 곳이 장착 칸이면 EquipSlotDrop.OnDrop이 이것보다 먼저 불림
        // 아이콘은 항상 원래 자리로 돌아감
        transform.SetParent(originalParent);
        imageRect.anchoredPosition = originalPosition;

        uiImage.raycastTarget = true;

        foreach (GameObject area in dropAreas)
        {
            area.SetActive(false);
        }

        // 크기·기울기 원래대로 (원래 부모로 돌아온 다음이라 원래 값 그대로) + 톡
        transform.localScale = baseScale;
        transform.localRotation = Quaternion.identity;
        UiJuice.Punch(this, 0.15f);
    }
}
