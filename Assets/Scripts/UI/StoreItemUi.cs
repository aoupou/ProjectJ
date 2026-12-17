// 상점 상품 누르면 설명 보여줌. 사기 버튼 누르면 GameSession으로 삼

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class StoreItemUi : MonoBehaviour
{
    [Header("상점 세부 사항 입력")]
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text Title;
    [SerializeField] private TMP_Text Concept;
    [SerializeField] private TMP_Text Detailstring;
    [SerializeField] private TMP_Text price;
    [SerializeField] private TMP_Text haveCount;
    [SerializeField] private StoreItemUi otherWindow;
    [SerializeField] private TMP_Text buyMessage;
    

    private ItemData SelectItem;
    private bool opened; // ShowDetail로 열린 적 있음 (Start가 닫지 않게)

    void Awake() // 새 공책 그림으로 바꾸고 글자·버튼 위치 맞춤 (ShopBookLayout)
    {
        ShopBookLayout.Apply(this, icon, Title, Concept, Detailstring, price, haveCount, buyMessage);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // 씬에서 꺼져 있던 창은 처음 열릴 때 Start가 불림 → 그때 끄면 처음 한 번은 열리자마자 닫힘 (상세창 가끔 안 뜨던 버그)
        if (!opened)
        {
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 아이템 상세정보 보기 창 
    /// </summary>
    /// <param name="key"></param> 아이템 키 
    public void ShowDetail(string key)
    {
        SelectItem = ItemDatabase.Get(key);

        if (SelectItem == null)
        {
            return;
        }
        if (otherWindow.gameObject.activeSelf)
        {
            // 반대쪽 창 위(구매 버튼 근처 등)를 누른 거면 무시 (창 밑에 깔린 아이템이 눌려서 바뀌는 것 막기)
            if (otherWindow.MouseOnWindow())
            {
                return;
            }

            otherWindow.HideDetail(); // 창 밖 아이템을 누르면 반대쪽 창 닫고 이걸 엶
        }

        icon.sprite = SelectItem.icon;
        Title.text = SelectItem.itemName;
        Concept.text = SelectItem.concept;
        Detailstring.text = SelectItem.effectText;
        price.text = SelectItem.price.ToString() + "구슬";
        haveCount.text = Inventory.ItemCount(key).ToString() + "개 보유중";

        if (GameSession.CanBuyItem(SelectItem))
        {
            buyMessage.text = "";
        }
        else
        {
            ShowPurchaseLocked();
        }

        opened = true;
        gameObject.SetActive(true);
        UiJuice.PopIn(this); // 창이 톡 열림
    }
    /// <summary>
    /// 아이템 구매 버튼 함수 
    /// </summary>
    // 살 때 구슬이랑 조건 한 번 더 확인
    public void Buy()
    {
        if (SelectItem == null)
        {
            return;
        }
        if (!GameSession.TryBuyItem(SelectItem))
        {
            if (!GameSession.CanBuyItem(SelectItem))
            {
                ShowPurchaseLocked();
                return;
            }

            buyMessage.color = Color.red;
            buyMessage.text = "구슬이 부족해요";
            UiJuice.Shake(buyMessage); // 덜덜
            return;
        }

        haveCount.text = Inventory.ItemCount(SelectItem.name).ToString() + "개 보유중";

        buyMessage.color = Color.black;
        buyMessage.text = "구매 완료";
        UiJuice.Punch(haveCount); // 보유 개수 톡
        UiJuice.Punch(icon, 0.15f);
        UiJuice.Punch(buyMessage);
    }

    private void ShowPurchaseLocked()
    {
        int requiredStage = 1;
        if (GameSession.IsStageCleared("Stg1"))
        {
            requiredStage = SelectItem.unlockStage;
        }
        buyMessage.color = Color.red;
        buyMessage.text = $"{requiredStage}스테이지 클리어 후 구매 가능";
    }
    /// <summary>
    /// 상세보기 창 끄기 함수 
    /// </summary>
    /// <param name="key"></param>
    public bool MouseOnWindow() // 마우스가 이 창 위에 있는지
    {
        if (Mouse.current == null)
        {
            return false;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        Camera camera = null;

        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            camera = canvas.worldCamera;
        }

        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, Mouse.current.position.ReadValue(), camera);
    }

    public void HideDetail()
    {
        gameObject.SetActive(false);
    }
}
