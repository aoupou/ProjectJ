using UnityEngine;
using UnityEngine.UI;

public class BattleItemUi : MonoBehaviour
{
    [SerializeField] private ItemManager itemManager;
    [SerializeField] private GameObject[] itemIcons;

    private void OnEnable()
    {
        if (itemManager == null)
            return;

        itemManager.SlotsChanged += RefreshSlots;
        RefreshSlots();
    }

    private void OnDisable()
    {
        if (itemManager != null)
            itemManager.SlotsChanged -= RefreshSlots;
    }

    public void ClickItem(int slotIndex)
    {
        if (itemManager != null)
            itemManager.ItemUse(slotIndex);
    }

    private void RefreshSlots()
    {
        for (int slot = 0; slot < itemIcons.Length; slot++)
        {
            GameObject icon = itemIcons[slot];
            if (icon == null)
                continue;

            ItemData item = itemManager.GetSlotItem(slot);
            if (item != null && icon.TryGetComponent(out Image image))
                image.sprite = item.icon;
            icon.SetActive(item != null);
        }
    }
}
