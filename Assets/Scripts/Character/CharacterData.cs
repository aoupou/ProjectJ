// 캐릭터 능력치와 스킬 표시 정보를 담는다. 전투 초기화와 적 행동 선택에 사용한다.

using UnityEngine;

// 캐릭터 하나의 스탯. 플레이어와 적이 같은 형식을 쓴다
// 구글 시트의 "캐릭터" 탭에서 가져와서 Assets/Resources/Characters에 자동으로 만들어짐
// (ProjectJ → 구글 시트 → 캐릭터 가져오기). 에셋 파일 이름 = 시트의 key
[CreateAssetMenu(fileName = "Character_", menuName = "ProjectJ/Character")]
[GameDatabase("캐릭터", "Characters")]
public class CharacterData : ScriptableObject
{
    [System.Serializable]
    private struct SkillDescription
    {
        [SerializeField] internal EnemySkillData skill;
        [SerializeField, InspectorName("스킬 이름")] internal string skillName;
        [SerializeField, TextArea(2, 5)] internal string description;
        [SerializeField, InspectorName("공격 범위 이미지")] internal Sprite attackRangeImage;
    }

    public string displayName;
    public int hp = 10;    // 시작 HP (1 = 반 칸, 10 = 하트 5칸)

    [Tooltip("최대 생명력")]
    public int maxHp;
    [Tooltip("이동 칸 수")]
    public int moveRange;
    [Tooltip("얼굴 아이콘 들어갈 자리")]
    public Sprite icon;
    public SpriteAnimationCollection enemyAnimations;
    [Tooltip("회피 확률 (0 ~ 1)")]
    public float missP;

    [Tooltip("추가 체력")]
    public int armor;
    [Tooltip("공격성 (0 = 공격안함 ~ 100 = 무조건 공격)"), Range(0, 100)]
    public int aggression;
    [Tooltip("플레이어와의 거리(칸)")]
    public int distance;

    [Header("적 스킬 설명")]
    [SerializeField] private SkillDescription[] skillDescriptions;

    internal int GetSkillPresentationOrder(EnemySkillData skill)
    {
        if (skillDescriptions != null)
        {
            for (int i = 0; i < skillDescriptions.Length; i++)
            {
                if (skillDescriptions[i].skill == skill)
                    return i;
            }
        }

        return int.MaxValue;
    }

    public void GetSkillPresentation(EnemySkillData skill, out string skillName, out string description, out Sprite attackRangeImage)
    {
        skillName = string.IsNullOrWhiteSpace(skill.displayName) ? skill.name : skill.displayName;

        if (skillDescriptions != null)
        {
            foreach (SkillDescription entry in skillDescriptions)
            {
                if (entry.skill == skill)
                {
                    if (!string.IsNullOrWhiteSpace(entry.skillName))
                        skillName = entry.skillName;
                    description = entry.description;
                    attackRangeImage = entry.attackRangeImage;
                    return;
                }
            }
        }

        description = skill.skillText;
        attackRangeImage = null;
    }
}
