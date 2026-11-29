using UnityEngine;

public class ItemManager : MonoBehaviour
{
    private bool[] usedSlots = new bool[Inventory.equipSlots.Length];
    private PlayerStats playerStats; 
    [SerializeField] private Battle battle;
    
    void Start()
    {
        playerStats = battle.PlayerStats;

        // 테스트용 아이템 넣기 - 상점 생기면 지우기
        Inventory.ItemPlus("Bandage");
        Inventory.ItemPlus("Candy");
        Inventory.ItemPlus("Candy");
        Inventory.ItemPlus("Glasses");

        // 칸에 끼우기
        Inventory.EquipItem("Bandage", 0);
        Inventory.EquipItem("Candy", 1);
        Inventory.EquipItem("Glasses", 2);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    /// <summary>
    /// 아이템 사용 처리 함수 
    /// </summary>
    /// <param name="slotIndex"> 아이템 슬롯 번호 </param>
    public bool ItemUse(int slotIndex)
    {
        string key = Inventory.equipSlots[slotIndex]; //아이템 슬롯 번호에 있는 키 추출  

        ItemData item = ItemDatabase.Get(key);

        if (usedSlots[slotIndex]) // true일 경우 리턴
        {
            return false;

        }

        else if (Inventory.equipSlots[slotIndex] == null) // 아이템이 없을 경우에도 리턴  
       
            return false;
        
        else //usedSlots[slotIndex] == false;
        {
            if (item.NeedsTile)
                return false;

            Inventory.UseItem(key, slotIndex); // 아이템 사용 처리 

            switch (item.effectType)
            {
                case ItemEffectType.Bandage:
                    playerStats.Heal(item.value);
                    battle.ShowPlayerHP();
                    break;

                case ItemEffectType.Candy:
                    playerStats.AddMaxHeal(item.value);
                    battle.ShowPlayerHP();
                    break;

                case ItemEffectType.Glasses:
                    playerStats.AddAcc(item.value, item.duration);
                    break;

                case ItemEffectType.PencilBoard:
                    playerStats.SetInvincibility(item.duration);
                    break;
            }

            usedSlots[slotIndex] = true; // 아이템 사용을 알림 
            Debug.Log("HP " + playerStats.CurrentHp + "/" + playerStats.MaxHp + ", 칸: " + Inventory.equipSlots[slotIndex] + ", 남은 개수: " + Inventory.ItemCount(key));
            return true;
        }
    }
}
