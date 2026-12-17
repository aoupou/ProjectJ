// 세 개의 스크롤 버튼이 정보 그룹의 세로 위치를 위, 아래, 기본 위치로 바꾼다.

using UnityEngine;

public class Scroll_UI : MonoBehaviour
{
    [SerializeField] private RectTransform InfoGroup;
    [SerializeField] private float Defalt_Y_Pos = 0f;
    [SerializeField] private float Down_Y_Pos = -682f;
    [SerializeField] private float Up_Y_Pos = 682f;
    
    // 버튼 연결은 그대로 두고 세 버튼이 공통으로 쓰는 세로 이동만 한곳에서 처리한다.
    public void ScrollUpUI() => SetGroupY(Up_Y_Pos);
    public void ScrollDownUI() => SetGroupY(Down_Y_Pos);
    public void Scroll2DefaltUI() => SetGroupY(Defalt_Y_Pos);

    private void SetGroupY(float y)
    {
        Vector2 position = InfoGroup.anchoredPosition;
        position.y = y;
        InfoGroup.anchoredPosition = position;
    }
}
