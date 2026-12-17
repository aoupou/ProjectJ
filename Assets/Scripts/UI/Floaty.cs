// UiJuice가 타이틀에 붙인다. 매 프레임 시작 위치를 기준으로 종이가 가볍게 움직이게 한다.

using UnityEngine;
using UnityEngine.UI;

// 천천히 위아래로 둥실 + 살짝 기우뚱 (타이틀 종이들, UiJuice가 붙임)
public class Floaty : MonoBehaviour
{
    public float height = 6f;  // 위아래 (UI 단위)
    public float angle = 1.2f; // 기우뚱 (도)
    public float speed = 1.2f;

    Vector3 startPosition;
    float startAngle;
    float wait;       // 종이마다 다르게 움직이게
    bool isButton;    // 버튼은 ButtonJuice가 기울이니까 여기선 안 기울임

    void Start()
    {
        startPosition = transform.localPosition;
        startAngle = transform.localEulerAngles.z;
        wait = Random.Range(0f, 6f);

        if (GetComponent<Button>() != null)
        {
            isButton = true;
        }
    }

    void Update()
    {
        float time = Time.unscaledTime * speed + wait;

        float y = Mathf.Sin(time) * height;
        transform.localPosition = startPosition + new Vector3(0f, y, 0f);

        if (isButton == false)
        {
            float nowAngle = Mathf.Sin(time * 0.7f) * angle;
            transform.localRotation = Quaternion.Euler(0f, 0f, startAngle + nowAngle);
        }
    }
}
