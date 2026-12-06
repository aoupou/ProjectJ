using UnityEngine;

// 천천히 위아래로 둥실 + 살짝 기우뚱 (타이틀 종이들, UiJuice가 붙임)
public class Floaty : MonoBehaviour
{
    public float height = 6f;  // 위아래 (UI 단위)
    public float angle = 1.2f; // 기우뚱 (도)
    public float speed = 1.2f;

    Vector3 startPosition;
    Quaternion startRotation;
    float phase; // 종이마다 다르게 움직이게

    void Start()
    {
        startPosition = transform.localPosition;
        startRotation = transform.localRotation;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        float wave = Mathf.Sin(Time.unscaledTime * speed + phase);
        transform.localPosition = startPosition + new Vector3(0f, wave * height, 0f);
        transform.localRotation = startRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * speed * 0.7f + phase) * angle);
    }
}
