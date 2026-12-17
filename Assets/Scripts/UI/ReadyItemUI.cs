// 준비 화면: 가진 아이템 보여주고 순서 정리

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
            int count = Inventory.ItemCount(itemKeys[i]);
            if (count == 0)
            {
                itemDatas[i].gameObject.SetActive(false);
            }
            else
            {
                itemDatas[i].gameObject.SetActive(true); // 테스트 창에서 늘렸을 때 다시 보이게
                ItemCount[i].text = count.ToString() + "개";
            } 
        }

        SortSlots();
    }

    // 가진 아이템을 해금 스테이지 순서로 앞 칸부터 채움 (상점이랑 같은 순서, 빈칸 없이)
    private Vector2[] slots; // 원래 칸 자리 (위 줄 왼쪽부터)

    static int CompareSlot(Vector2 a, Vector2 b)
    {
        return ItemIconLayout.CompareSlots(a, b, 0.5f);
    }

    private void SortSlots()
    {
        if (slots == null) // 처음 한 번 씬에 놓인 자리 기억
        {
            slots = new Vector2[itemDatas.Length];

            for (int i = 0; i < itemDatas.Length; i++)
            {
                slots[i] = itemDatas[i].GetComponent<RectTransform>().anchoredPosition;
            }

            System.Array.Sort(slots, CompareSlot); // 위 줄 왼쪽부터
        }

        // 상점이랑 같은 순서 (해금 스테이지 → 이름)
        int[] order = new int[itemDatas.Length];

        for (int i = 0; i < order.Length; i++)
        {
            order[i] = i;
        }

        System.Array.Sort(order, CompareIndex);

        int slot = 0;

        foreach (int i in order)
        {
            if (!itemDatas[i].activeSelf) // 없는 아이템은 칸 안 차지
            {
                continue;
            }

            itemDatas[i].GetComponent<RectTransform>().anchoredPosition = slots[slot];
            slot++;
        }
    }

    private int CompareIndex(int a, int b)
    {
        ItemData dataA = ItemDatabase.Get(itemKeys[a]);
        ItemData dataB = ItemDatabase.Get(itemKeys[b]);

        if (dataA == null || dataB == null) // 데이터 없는 건 뒤로
        {
            return (dataA == null).CompareTo(dataB == null);
        }

        return ItemIconLayout.CompareItems(dataA, dataB);
    }
}
