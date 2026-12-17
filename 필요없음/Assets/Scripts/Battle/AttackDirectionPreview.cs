// Unity가 포인터 진입과 이탈을 알리면 공격 범위 이미지를 켜거나 끈다.

using UnityEngine;
using UnityEngine.EventSystems;

public class AttackDirectionPreview : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject attackRangeImage;

    public void OnPointerEnter(PointerEventData eventData)
    {
        attackRangeImage.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        attackRangeImage.SetActive(false);
    }
}