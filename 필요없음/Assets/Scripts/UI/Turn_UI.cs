// 이전 전투 코드 Old_Battle이 SetTurn으로 넘긴 턴 수를 화면에 쓴다.

using TMPro;
using UnityEngine;

public class Turn_UI : MonoBehaviour
{
    public TextMeshProUGUI turnText;

    public void SetTurn(int turn)
    {
        turnText.text = $"{turn}";
    }
}