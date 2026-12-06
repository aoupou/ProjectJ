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

    public void ShowDescription()
    {
        if (descriptionText == null)
            return;
        if (SkillRange == null)
            return;

        int level = GameSession.GetUpgradeLevel(weaponType);
        WeaponData weapon = WeaponDatabase.Get($"{weaponType}_{level}");

        descriptionText.text = weapon != null
            ? weapon.weaponText
            : "스킬 설명이 없습니다.";

        Sprite RangeSprite = SkillRange != null && level < SkillRange.Length ? SkillRange[level] : null;

        if (RangeImage == null) // 범위 그림 칸이 아직 인스펙터에 안 넣어져 있으면 설명 글만
            return;

        RangeImage.sprite = RangeSprite;
        RangeImage.enabled = RangeSprite != null;
    }
}
