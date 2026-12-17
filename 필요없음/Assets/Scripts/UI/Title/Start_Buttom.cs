// 타이틀에서 시작 버튼 클릭을 감지하면 ComicPlayer에 도입 만화와 스테이지 선택 씬을 요청한다.

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Start_Buttom : MonoBehaviour
{
    [SerializeField] private LayerMask buttonLayer;

    private Camera mainCamera;

    private void Start()
    {
        mainCamera = Camera.main;
    }
    private void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (MposSensor())
            {
                StartGame();
            }
        }
    }

    public void StartGame() // 씬을 이동시키는 코드
    {
        ComicPlayer.Play("Start", "stage_choice"); // 처음 시작하면 만화 보고 스테이지 선택
    }

    bool MposSensor()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();

        Vector2 worldPosition =
            mainCamera.ScreenToWorldPoint(mousePosition);

        Collider2D hit =
            Physics2D.OverlapPoint(worldPosition, buttonLayer);

        return hit != null && (hit.gameObject == gameObject);
    }
}