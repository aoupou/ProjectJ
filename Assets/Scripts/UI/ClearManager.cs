// 결과 화면이 열리면 Battle이 넘긴 결과를 받아 구슬을 지급하고 해금 정보를 표시한다.

using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ClearManager : MonoBehaviour
{
    [Header("스크립트")]
    Battle battle;
    [SerializeField] private ClearData clearData;

    [Header("텍스트")]
    [SerializeField] private TMP_Text ClearTurn;
    [SerializeField] private TMP_Text ClearHp;
    [SerializeField] private TMP_Text[] Unlock;
    [SerializeField] private TMP_Text UnlockMain;
    [SerializeField] private TMP_Text Gold;
    [SerializeField] private TMP_Text TotalGold;

    [Header("이미지")]
    [SerializeField] private Image[] UnlockImages;

    [Header("받아 올 정보들")]
    private int totalGold;
    private static ClearData pendingResult;
    private bool rewardProcessed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPendingResult() => pendingResult = null;

    public static void SetPendingResult(ClearData result) => pendingResult = result;

    private void OnEnable()
    {
        if (pendingResult != null)
        {
            clearData = pendingResult;
            pendingResult = null;
            rewardProcessed = false;
        }

        if (clearData == null || !clearData.HasResult)
            return;
        StageClear();
        ShowInfo();
    }

    // 최초 승리에만 추가 구슬을 더한다. 같은 결과 화면이 다시 켜져도 보상을 두 번 지급하지 않는다.
    private void StageClear()
    {
        int reward = clearData.Gold + (clearData.IsFirstClear ? clearData.FirstGold : 0);
        if (!rewardProcessed && reward > 0)
            GameSession.AddBeads(reward);

        rewardProcessed = true;
        totalGold = GameSession.Beads;
    }
    private void ShowInfo()
    {
        ClearTurn.text = ClearTurn != null ? ClearTurn.text = $"최종 턴 수 \n {clearData.Turns}" : "오류";
        ClearHp.text = ClearHp != null ? ClearHp.text = $"남은 HP \n {clearData.RemainingHp} / {clearData.MaxHp}" : "오류";
        Gold.text = Gold != null ?  clearData.IsFirstClear ? 
            Gold.text = $"획득 구슬 : (최초){clearData.FirstGold} + {clearData.Gold}" : Gold.text = $"획득 구슬 : {clearData.Gold}" 
            : "오류";
        TotalGold.text = TotalGold != null ? TotalGold.text = $"총 구슬 : {totalGold}" : "오류";
        UploadUnlock();

    }
    private void UploadUnlock()
    {
        int count = clearData.IsFirstClear ? (clearData.Unlock?.Length ?? 0) : 0;

        if (UnlockMain != null)
            UnlockMain.gameObject.SetActive(count > 0);

        for (int i = 0; i < Unlock.Length; i++)
        {
            if (Unlock[i] == null)
                continue;

            bool show = i < count;
            Unlock[i].text = show ? clearData.Unlock[i] : "";
            Unlock[i].gameObject.SetActive(show);
        }

        Sprite[] sprites = clearData.UnlockSprite;
        for (int i = 0; i < UnlockImages.Length; i++)
        {
            Image image = UnlockImages[i];
            if (image == null)
                continue;

            image.gameObject.SetActive(i < count);

            Sprite sprite = i < count && sprites != null && i < sprites.Length
                ? sprites[i]
                : null;

            image.sprite = sprite;
            image.enabled = sprite != null;
        }
    }
}
