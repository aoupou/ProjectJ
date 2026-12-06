using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_tojo : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject ui;
    [SerializeField] private TMP_Text map_size;
    [SerializeField] private Image stageImage;
    [SerializeField] private Stage_sellect stg_info;
    public Stage_sellect stageSellect => stg_info;
    public enum Stage_sellect
    {
        stage1 = 0,
        stage2,
        stage3,
        stage4,
        only_UI,
        UI_out,
    }
    public void UI_tojoda()
    {
        switch(stg_info)
        {
            case Stage_sellect.stage1:
            {
                    OpenStage1();
                    break;
            }
            case Stage_sellect.stage2:
            {
                    OpenStage2();
                    break;
            }
            case Stage_sellect.stage3:
            {
                    OpenStage3();
                    break;
            }
            case Stage_sellect.stage4:
            {
                    OpenStage4();
                    break;
            }
            case Stage_sellect.only_UI:
            {
                    Only_UI();
                    break;
            }
            case Stage_sellect.UI_out:
            {
                    UI_out();
                    break;
            }
        }
    }
    public void StageTo(Stage_sellect destination)
    {
        stg_info = destination;
        UI_tojoda();
    }
    private void OpenStage1()
    {
        ui.SetActive(true);
        map_size.text = "스테이지1 정보";
        ShowStageCard(1);
    }
    private void OpenStage2()
    {
        ui.SetActive(true);
        map_size.text = "스테이지2 정보";
        ShowStageCard(2);
    }
    private void OpenStage3()
    {
        ui.SetActive(true);
        map_size.text = "스테이지3 정보";
        ShowStageCard(3);
    }
    private void OpenStage4()
    {
        ui.SetActive(true);
        map_size.text = "스테이지4 정보";
        ShowStageCard(4);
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

    private void Only_UI()
    {
        ui.SetActive(true);
    }
    private void UI_out()
    {
        ui.SetActive(false);
    }
}
