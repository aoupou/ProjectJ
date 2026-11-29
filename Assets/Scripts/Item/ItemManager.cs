using Unity.VisualScripting;
using UnityEngine;

public class ItemManager : MonoBehaviour
{
    private bool[] usedSlots = new bool[Inventory.equipSlots.Length];
    [Serialize] private PlayerStats playerStats;

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    /// <summary>
    /// 아이템 사용 처리 함수 
    /// </summary>
    /// <param name="slotIndex"> 아이템 슬롯 번호 </param>
    public void ItemUse(int slotIndex)
    {
        string key = Inventory.equipSlots[slotIndex]; //아이템 슬롯 번호에 있는 키 추출  

        ItemData item = ItemDatabase.Get(key);

        if (usedSlots[slotIndex]) // true일 경우 리턴
            return;

        else if (Inventory.equipSlots[slotIndex] == null) // 아이템이 없을 경우에도 리턴  
            return;
        
        else //usedSlots[slotIndex] == false;
        {
            if (item.NeedsTile)
                return;
            
            Inventory.UseItem(key, slotIndex); // 아이템 사용 처리 
            
            switch (item.effectType)
            {
                case ItemEffectType.Bandage:
                    playerStats.Heal(item.value);
                    break;

                case ItemEffectType.Candy:
                    playerStats.AddMaxHeal(item.value);
                    break;
                
                case ItemEffectType.Glasses:
                    playerStats.AddAcc(item.value, item.duration);
                    break;
                
                case ItemEffectType.PencilBoard:
                    playerStats.SetInvincibility(item.duration);
                    break;
            }
            
            usedSlots[slotIndex] = true; // 아이템 사용을 알림 
        }
    }
}
