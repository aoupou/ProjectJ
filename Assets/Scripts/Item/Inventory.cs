// 장착 칸 + 가진 개수 확인 (개수 바꾸는 건 GameSession)

using UnityEngine;

public static class Inventory 
{
    
    public static string[] equipSlots = new string[3];
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {    
        equipSlots = new string[3];
    }

    /// <summary> 아이템 개수 추가해주는 함수 (추후 상점과 연결 필요) </summary>
    /// <param name="key"> 아이템 키 받아오는 매개 변수 </param>
    public static void ItemPlus(string key)
    {
        GameSession.ChangeItemCount(key, 1);
    }

    /// <summary> 아이템 개수 계산해주는 함수 </summary>
    /// <param name="key"> 아이템 키 받아오는 매개 변수 </param>
    public static int ItemCount(string key)
    {
        return GameSession.GetItemCount(key);
    }

    /// <summary> 아이템 슬롯에 아이템 장착 시, 검사하는 함수 </summary>
    /// <param name="key"> 아이템 키 </param>
    /// <param name="slotIndex"> 낄려고 하는 아이템 슬롯 번호 </param>
    public static void EquipItem(string key , int slotIndex)
    {
        if (ItemCount(key) == 0) // 아이템 개수 확인 
        {
            return;
        }
        
        for (int i = 0; i < equipSlots.Length; i++) // 아이템 슬롯에 중복된 아이템 있는지 검사 
        {
            if (equipSlots[i] == key)
            {
                return;
            }
        }

        if (equipSlots[slotIndex] != null) // 현재 슬롯이 비어있는지 검사 
        {
            return;
        }

        equipSlots[slotIndex] = key; // 모든 검사 통과시 아이템 슬롯에 아이템 추가 
    }
    
    /// <summary> 아이템 장착 해제하는 함수 </summary>
    /// <param name="slotIndex"> 빼려고하는 아이템 슬롯 번호 </param>
    public static void DequipItem(int slotIndex)
    {
        equipSlots[slotIndex] = null;
    }
    
    /// <summary> 아이템 사용 시, 아이템 사용 횟수를 깍는 함수 </summary>
    /// <param name="key"> 아이템 키 </param>
    /// <param name="slotIndex"> 사용한 아이템 슬롯 번호 </param>
    public static void UseItem (string key,  int slotIndex)
    {
        int count = ItemCount(key);
        if (count <= 0)
        {
            return;
        }

        GameSession.ChangeItemCount(key, -1);

        if (count == 1)
        {
            equipSlots[slotIndex] = null;
        }
    }
}
