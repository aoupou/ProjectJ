// 스테이지 선택 버튼과 DragIMG가 요청한 카드와 안내 화면을 열거나 닫는다.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_tojo : MonoBehaviour
{
    [SerializeField] private GameObject ui;
    [SerializeField] private TMP_Text map_size;
    [SerializeField] private Image stageImage;
    [SerializeField] private Stage_sellect stg_info;
    public enum Stage_sellect
    {
        stage1 = 0,
        stage2,
        stage3,
        stage4,
        only_UI,
        UI_out,
    }

    // 기존 OnClick 진입점이다. 안내 창의 열기와 닫기는 스테이지 카드 선택과 구분한다.
    public void UI_tojoda()
    {
        if (stg_info == Stage_sellect.only_UI || stg_info == Stage_sellect.UI_out)
        {
            ui.SetActive(stg_info == Stage_sellect.only_UI);
            return;
        }

        ShowStage((int)stg_info + 1);
    }

    // 카드 파일은 1부터, 씬에 저장된 stage1 열거형은 0부터 시작한다.
    public void ShowStage(int stageNumber)
    {
        if (stageNumber < 1 || stageNumber > 4)
            return;

        stg_info = (Stage_sellect)(stageNumber - 1);
        ui.SetActive(true);
        map_size.text = $"스테이지{stageNumber} 정보";
        ShowStageCard(stageNumber);
    }

    // 스테이지 정보 카드 (Resources/StageInfo/stage_1~4.png)
    // 쪽지 4개가 각자 UI_tojo를 가지고 있어서 카드는 하나만 만들어 같이 씀
    private static Image stageCard;

    private void ShowStageCard(int stage)
    {
        if (stageCard == null) // 처음엔 코드로 만듦 (씬 수정 없음)
        {
            GameObject cardObject = new GameObject("StageCard", typeof(RectTransform));
            cardObject.transform.SetParent(map_size.transform.parent, false);
            cardObject.transform.SetSiblingIndex(map_size.transform.GetSiblingIndex()); // 화이트보드 위, 쪽지 아래

            stageCard = cardObject.AddComponent<Image>();
            stageCard.preserveAspect = true;
            stageCard.raycastTarget = false;

            // 화이트보드 오른쪽 빈 곳 (네모칸 옆)
            RectTransform cardRect = cardObject.GetComponent<RectTransform>();
            cardRect.anchoredPosition = new Vector2(515f, 314f);
            cardRect.sizeDelta = new Vector2(740f, 324f);
        }

        stageCard.sprite = Resources.Load<Sprite>("StageInfo/stage_" + stage);
        stageCard.gameObject.SetActive(true);
        UiJuice.PopIn(stageCard); // 카드 톡

        map_size.gameObject.SetActive(false); // "스테이지N 정보" 글자 대신 카드
    }
}
