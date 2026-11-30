using UnityEngine;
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

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 아이템 상세정보 보기 창 
    /// </summary>
    /// <param name="key"></param> 아이템 키 
    public void ShowDetail(string key)
    {
        SelectItem = ItemDatabase.Get(key);

        if (SelectItem == null)
            return;
        if (otherWindow.gameObject.activeSelf)
            return;

        icon.sprite = SelectItem.icon;
        Title.text = SelectItem.itemName;
        Concept.text = SelectItem.concept;
        Detailstring.text = SelectItem.effectText;
        price.text = SelectItem.price.ToString() + "구슬";
        haveCount.text = Inventory.ItemCount(key).ToString() + "개 보유중";

        buyMessage.text = "";

        gameObject.SetActive(true);
    }
    /// <summary>
    /// 아이템 구매 버튼 함수 
    /// </summary>
    public void  Buy()
    {
        if (SelectItem == null)
            return;
        if (!GameSession.TrySpendBeads(SelectItem.price))
        {
            buyMessage.color = Color.red;
            buyMessage.text = "구슬이 부족해요";
            return;
        }

        Inventory.ItemPlus(SelectItem.name);
        haveCount.text = Inventory.ItemCount(SelectItem.name).ToString() + "개 보유중";

        buyMessage.color = Color.black;
        buyMessage.text = "구매 완료";
    }
    /// <summary>
    /// 상세보기 창 끄기 함수 
    /// </summary>
    /// <param name="key"></param>
    public void HideDetail()
    {
        gameObject.SetActive(false);
    }
}
