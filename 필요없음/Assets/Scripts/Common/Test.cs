// 매 프레임 마우스 위치를 월드 좌표로 바꿔 충돌 영역에 들어왔는지 콘솔에 표시한다.

using UnityEngine;
using UnityEngine.InputSystem;

public class Test : MonoBehaviour
{
    private Collider2D tri;

    private void Start()
    {
        tri = GetComponent<Collider2D>();
    }

    private void Update()
    {
        Vector2 Mpos = Mouse.current.position.ReadValue();

        Vector2 Wpos =
            Camera.main.ScreenToWorldPoint(Mpos);

        if (tri.OverlapPoint(Wpos))
        {
            Debug.Log("!");
        }
    }
}