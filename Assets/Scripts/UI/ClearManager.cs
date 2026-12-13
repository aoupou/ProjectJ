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

    private void StageClear()
    {
<<<<<<< HEAD
        int reward = clearData.Gold + (clearData.IsFirstClear ? clearData.FirstGold : 0);
        if (!rewardProcessed && reward > 0)
            GameSession.AddBeads(reward);

        rewardProcessed = true;
=======
        if (!clearData.IsFirst) // 상시
            GameSession.AddBeads(clearData.Gold);
        else if (clearData.IsFirst) // 최초클 시
            GameSession.AddBeads(clearData.FirstGold + clearData.Gold);
    
>>>>>>> 0b204db4d2894d20b59f1f13f7787adda94b013c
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
