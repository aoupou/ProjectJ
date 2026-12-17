// 매 프레임 GameSession 잔액을 읽어 표시 숫자가 실제 구슬 수에 도달할 때까지 움직인다.

using UnityEngine;
using TMPro;

public class ShopBeadUi : MonoBehaviour
{
    [SerializeField] private TMP_Text beadText;

    private int lastDisplayedBeads = -1;
    private float shown = -1f; // 화면에 보이는 숫자 (진짜 개수까지 촤라락 따라감)

    // 현재 구슬 개수를 계속 보여줌. 바뀌면 숫자가 굴러가고 톡 튐
    void Update()
    {
        int beads = GameSession.Beads;

        if (shown < 0f) // 처음엔 바로
            shown = beads;

        if (Mathf.RoundToInt(shown) != beads)
        {
            if (Mathf.Abs(shown - beads) < 0.5f)
                shown = beads;
            else
                shown = Mathf.MoveTowards(shown, beads, Mathf.Max(30f, Mathf.Abs(beads - shown) * 6f) * Time.unscaledDeltaTime);

            if (Mathf.RoundToInt(shown) == beads)
                UiJuice.Punch(beadText);
        }

        int displayedBeads = Mathf.RoundToInt(shown);
        if (displayedBeads != lastDisplayedBeads)
        {
            beadText.text = displayedBeads.ToString();
            lastDisplayedBeads = displayedBeads;
        }
    }
}
