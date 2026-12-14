using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkillInfoEntry : MonoBehaviour
{
    [SerializeField] private TMP_Text skillName;
    [SerializeField] private TMP_Text damageText;
    [SerializeField] private TMP_Text accuracyText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Image rangeImage;

    public void Setup(string name, int hitPercent, string description, List<AttackCell> cells,
        Sprite range)
    {
        skillName.text = name;
        damageText.text = $"피해량 {WeaponSkillInfo.FormatDamage(cells)}";
        accuracyText.text = $"명중률 {hitPercent}%";

        descriptionText.text = description;
        descriptionText.gameObject.SetActive(!string.IsNullOrWhiteSpace(description));
        rangeImage.sprite = range;
        rangeImage.gameObject.SetActive(range != null);
    }
}
