using UnityEngine;

public class BattleItemUi : MonoBehaviour
{
    [SerializeField] private ItemManager itemManager;
    [SerializeField] private GameObject[] itemIcons; // 칸마다 자식 아이콘 (0, 1, 2)

    /// <summary>
    /// 아이템 칸 버튼 누를 때 부르는 함수
    /// </summary>
    /// <param name="slotIndex"> 아이템 슬롯 번호 </param>
    public void ClickItem(int slotIndex)
    {
        bool used = itemManager.ItemUse(slotIndex);

        if (used) // 진짜 썼을 때만 아이콘 끄기
        {
            itemIcons[slotIndex].SetActive(false);
        }
    }
}
