using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReadyItemUI : MonoBehaviour
{
    [SerializeField]private GameObject[] itemDatas ;
    [SerializeField]private string[] itemKeys ;
    [SerializeField]private TMP_Text[] ItemCount ;

    public void Start()
    {

        CheakInventory();
    }

    public void CheakInventory()
    {
        for (int i = 0; i < itemDatas.Length; i++)
        {
            if (Inventory.ItemCount(itemKeys[i]) == 0)
                itemDatas[i].gameObject.SetActive(false);
            else
            {
                int count = Inventory.ItemCount(itemKeys[i]);
                itemDatas[i].gameObject.SetActive(true); // 테스트 창에서 늘렸을 때 다시 보이게
                ItemCount[i].text = count.ToString() + "개";
            } 
        }
    }
}



