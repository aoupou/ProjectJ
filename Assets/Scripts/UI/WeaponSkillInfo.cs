using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WeaponSkillInfo : MonoBehaviour
{
    [SerializeField] private UpgradeType weaponType;
    [SerializeField] private TMP_Text descriptionText;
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
        if (descriptionText == null && RangeImage == null)
            return;

        int level = GameSession.GetUpgradeLevel(weaponType);

        if (descriptionText != null)
        {
            WeaponData weapon = WeaponDatabase.Get($"{weaponType}_{level}");
            descriptionText.text = weapon != null ? weapon.weaponText : "스킬 설명이 없습니다.";
        }

        if (RangeImage != null)
        {
            RangeImage.sprite = GetRangeSprite(level);
            RangeImage.enabled = RangeImage.sprite != null;
        }
    }
}
