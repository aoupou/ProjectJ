using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WeaponSkillInfo : MonoBehaviour
{
    [SerializeField] private UpgradeType weaponType;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text accText;
    [SerializeField] private TMP_Text dmgText;
    [SerializeField] private Image RangeImage;
    [SerializeField] private Sprite[] SkillRange;


    private void OnEnable()
    {
        ShowDescription();
    }

    public UpgradeType WeaponType => weaponType;

    public Sprite GetRangeSprite(int level)
    {
        return SkillRange != null && level >= 0 && level < SkillRange.Length
            ? SkillRange[level]
            : null;
    }

    public void ShowDescription()
    {
        if (descriptionText == null && accText == null && dmgText == null && RangeImage == null)
            return;

        int level = GameSession.GetUpgradeLevel(weaponType);

        WeaponData weapon = WeaponDatabase.Get($"{weaponType}_{level}");

        if (descriptionText != null)
        {
            descriptionText.text = weapon != null ? weapon.weaponText : "스킬 설명이 없습니다.";
        }

        if (accText != null)
        {
            string accuracy = weapon != null ? $"{weapon.hitP}%" : "-";
            accText.text = $"명중률\n{accuracy}";
        }

        if (dmgText != null)
            dmgText.text = $"무기 데미지\n{FormatDamage(weapon)}";

        if (RangeImage != null)
        {
            RangeImage.sprite = GetRangeSprite(level);
            RangeImage.enabled = RangeImage.sprite != null;
        }
    }

    internal static string FormatDamage(WeaponData weapon)
    {
        if (weapon == null || weapon.weaponRD == null || weapon.weaponRD.Count == 0)
            return "-";

        int minDamage = weapon.weaponRD[0].damage;
        int maxDamage = minDamage;
        foreach (AttackCell cell in weapon.weaponRD)
        {
            minDamage = Mathf.Min(minDamage, cell.damage);
            maxDamage = Mathf.Max(maxDamage, cell.damage);
        }

        return minDamage == maxDamage ? $"{minDamage}" : $"{minDamage}~{maxDamage}";
    }
}
