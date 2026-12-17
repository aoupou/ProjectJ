// Battle이 전투를 준비하거나 적이 바뀔 때 무기와 적 기술 목록을 SkillInfoEntry로 채운다.

using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkillInfoPanel : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private SkillInfoEntry entryPrefab;

    public void ShowPlayerWeapons(WeaponSkillInfo[] weapons)
    {
        Clear("플레이어 스킬");

        foreach (WeaponSkillInfo info in weapons)
        {
            if (info == null)
                continue;

            int level = GameSession.GetUpgradeLevel(info.WeaponType);
            WeaponData weapon = WeaponDatabase.Get($"{info.WeaponType}_{level}");
            if (weapon == null)
                continue;

            string name = string.IsNullOrWhiteSpace(weapon.displayName) ? weapon.name : weapon.displayName;
            SkillInfoEntry entry = Instantiate(entryPrefab, scroll.content);
            entry.Setup(name, weapon.hitP, weapon.weaponText, weapon.weaponRD, info.GetRangeSprite(level));
        }
    }

    public void ShowEnemySkills(CharacterData enemy, List<EnemySkillData> skills)
    {
        Clear(skills.Count > 0 ? "적 스킬" : "적 스킬\n등록된 스킬 없음");

        IEnumerable<EnemySkillData> orderedSkills = enemy != null
            ? skills.OrderBy(enemy.GetSkillPresentationOrder)
            : skills;

        foreach (EnemySkillData skill in orderedSkills)
        {
            string name = string.IsNullOrWhiteSpace(skill.displayName) ? skill.name : skill.displayName;
            string description = skill.skillText;
            Sprite range = null;
            if (enemy != null)
                enemy.GetSkillPresentation(skill, out name, out description, out range);

            SkillInfoEntry entry = Instantiate(entryPrefab, scroll.content);
            entry.Setup(name, skill.hitP, description, skill.skillRD, range);
        }
    }

    private void Clear(string title)
    {
        foreach (Transform child in scroll.content)
        {
            if (child == heading.transform)
                continue;

            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        heading.text = title;
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
    }
}
