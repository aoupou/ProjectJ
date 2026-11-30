using UnityEngine;
using System.Collections.Generic;

public static class Inventory 
{
    public static Dictionary<string, int> items = new Dictionary<string, int>(); // 처음부터 빈 목록 (null 방지)
    
    public static string[] equipSlots = new string[3];
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {    
        items = new Dictionary<string, int>();
        equipSlots = new string[3];
    }

    /// <summary> 아이템 개수 추가해주는 함수 (추후 상점과 연결 필요) </summary>
    /// <param name="key"> 아이템 키 받아오는 매개 변수 </param>
    public static void ItemPlus(string key)
    {
        if(items.ContainsKey(key))
            items[key] ++;
        else // !items.ContainsKey(key) 
            items.Add(key, 1);
    }

    /// <summary> 아이템 개수 계산해주는 함수 </summary>
    /// <param name="key"> 아이템 키 받아오는 매개 변수 </param>
    public static int ItemCount(string key)
    {
        return items.ContainsKey(key) ? items[key] : 0;  
    }

    /// <summary> 아이템 슬롯에 아이템 장착 시, 검사하는 함수 </summary>
    /// <param name="key"> 아이템 키 </param>
    /// <param name="slotIndex"> 낄려고 하는 아이템 슬롯 번호 </param>
    public static void EquipItem(string key , int slotIndex)
    {
        if (ItemCount(key) == 0) // 아이템 개수 확인 
            return;
        
        for (int i = 0; i < equipSlots.Length; i++) // 아이템 슬롯에 중복된 아이템 있는지 검사 
        {
            if (equipSlots[i] == key)
                return;
        }

        if (equipSlots[slotIndex] != null) // 현재 슬롯이 비어있는지 검사 
            return;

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
        items[key] -= 1;

        if (items[key] == 0)
            equipSlots[slotIndex] = null;
    }
}
