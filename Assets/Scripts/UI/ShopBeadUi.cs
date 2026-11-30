using UnityEngine;
using TMPro;

public class ShopBeadUi : MonoBehaviour
{
    [SerializeField] private TMP_Text beadText;

    // 현재 구슬 개수를 계속 보여줌
    void Update()
    {
        beadText.text = GameSession.Beads.ToString();
    }
}
