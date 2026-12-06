using UnityEngine;
using UnityEngine.EventSystems;

// 버튼 하나에 붙는 것: 올리면 1.06배, 누르면 0.92배, 떼면 톡
public class ButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    Vector3 baseScale;
    float target = 1f;
    float now = 1f;
    bool inside;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    void OnDisable()
    {
        if (Mathf.Abs(now - 1f) > 0.001f) // 연출 중이었으면 원래 크기로
            transform.localScale = baseScale;

        now = 1f;
        target = 1f;
        inside = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // 가만히 있을 때 크기를 원래 크기로 다시 잼 (다른 코드가 크기를 바꿨을 수도 있어서, 상점 상세창 버튼)
        if (Mathf.Abs(now - 1f) < 0.001f && Mathf.Abs(target - 1f) < 0.001f)
            baseScale = transform.localScale;

        inside = true;
        target = JuiceSettings.buttonHoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        inside = false;
        target = 1f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        target = JuiceSettings.buttonPressScale;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        now = JuiceSettings.buttonReleaseScale; // 떼는 순간 톡
        target = inside ? JuiceSettings.buttonHoverScale : 1f;
    }

    void Update()
    {
        if (Mathf.Abs(now - target) < 0.001f)
            return;

        now = Mathf.Lerp(now, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        transform.localScale = baseScale * now;
    }
}
