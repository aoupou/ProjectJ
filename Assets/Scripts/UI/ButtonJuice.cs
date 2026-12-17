// Unity의 포인터 이벤트에 따라 버튼의 크기와 기울기를 바꾸고 비활성화할 때 복원한다.

using UnityEngine;
using UnityEngine.EventSystems;

// 버튼에 붙음 (UiJuice가 씬 열릴 때 붙여 줌)
// 마우스 올리면 종이 카드 집는 것처럼 살짝 커지고 기울어짐, 누르면 꾹, 떼면 톡
public class ButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    Vector3 startScale;
    float startAngle;
    float tilt; // 버튼마다 기우는 방향 다르게

    float size = 1f;
    float angle = 0f;
    float targetSize = 1f;
    float targetAngle = 0f;
    bool mouseOn;
    bool moving;

    void Awake()
    {
        startScale = transform.localScale;
        startAngle = transform.localEulerAngles.z;

        tilt = 2.5f;

        if (Random.value < 0.5f)
        {
            tilt = -2.5f;
        }
    }

    void OnDisable()
    {
        // 움직이는 중에 꺼지면 원래대로
        if (moving)
        {
            transform.localScale = startScale;
            transform.localRotation = Quaternion.Euler(0f, 0f, startAngle);
        }

        size = 1f;
        angle = 0f;
        targetSize = 1f;
        targetAngle = 0f;
        mouseOn = false;
        moving = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // 가만히 있을 때 원래 크기를 다시 잼 (상점 상세창 버튼은 다른 코드가 크기를 바꿈)
        if (moving == false)
        {
            startScale = transform.localScale;
            startAngle = transform.localEulerAngles.z;
        }

        mouseOn = true;
        targetSize = JuiceSettings.buttonHoverScale;
        targetAngle = tilt;
        moving = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        mouseOn = false;
        targetSize = 1f;
        targetAngle = 0f;
        moving = true;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        targetSize = JuiceSettings.buttonPressScale;
        targetAngle = 0f;
        moving = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        size = JuiceSettings.buttonReleaseScale; // 떼는 순간 톡

        if (mouseOn)
        {
            targetSize = JuiceSettings.buttonHoverScale;
            targetAngle = tilt;
        }
        else
        {
            targetSize = 1f;
            targetAngle = 0f;
        }

        moving = true;
    }

    void Update()
    {
        if (moving == false)
        {
            return;
        }

        // 목표 쪽으로 조금씩
        size = Mathf.Lerp(size, targetSize, Time.unscaledDeltaTime * 15f);
        angle = Mathf.Lerp(angle, targetAngle, Time.unscaledDeltaTime * 15f);

        // 거의 다 왔으면 멈춤
        if (Mathf.Abs(size - targetSize) < 0.001f && Mathf.Abs(angle - targetAngle) < 0.01f)
        {
            size = targetSize;
            angle = targetAngle;

            if (targetSize == 1f && targetAngle == 0f)
            {
                moving = false;
            }
        }

        transform.localScale = startScale * size;
        transform.localRotation = Quaternion.Euler(0f, 0f, startAngle + angle);
    }
}
