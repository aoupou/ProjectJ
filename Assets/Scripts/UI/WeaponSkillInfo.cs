using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WeaponSkillInfo : MonoBehaviour
{
    [SerializeField] private UpgradeType weaponType;
    [SerializeField] private Image RangeImage;
    [SerializeField] private Sprite[] SkillRange;


    private void OnEnable()
    {
        RefreshRangeImage();
    }

    public UpgradeType WeaponType => weaponType;

    public Sprite GetRangeSprite(int level)
    {
        return SkillRange != null && level >= 0 && level < SkillRange.Length
            ? SkillRange[level]
            : null;
    }

    private void RefreshRangeImage()
    {
        if (RangeImage == null)
            return;

        int level = GameSession.GetUpgradeLevel(weaponType);
        RangeImage.sprite = GetRangeSprite(level);
        RangeImage.enabled = RangeImage.sprite != null;
    }


    internal static string FormatDamage(WeaponData weapon) => FormatDamage(weapon?.weaponRD);

    internal static string FormatDamage(List<AttackCell> cells)
    {
        if (cells == null || cells.Count == 0)
            return "-";

        int minDamage = cells[0].damage;
        int maxDamage = minDamage;
        foreach (AttackCell cell in cells)
        {
            minDamage = Mathf.Min(minDamage, cell.damage);
            maxDamage = Mathf.Max(maxDamage, cell.damage);
        }

        return minDamage == maxDamage ? $"{minDamage}" : $"{minDamage}~{maxDamage}";
    }
}
