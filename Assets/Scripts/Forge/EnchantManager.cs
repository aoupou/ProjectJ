using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class EnchantManager : MonoBehaviour
{
    [Header("강화 설정")]
    [SerializeField] private Upgrade upgrade;
    [SerializeField] private Button enchantButton;
    public WeaponData selectWeapon;

    [Header("대장간 UI")]
    [SerializeField] private GameObject Plus;
    [SerializeField] private GameObject ChoiceEnchant;
    [SerializeField] private GameObject SellectedItem;
    [SerializeField] private TMP_Text EnchantName;
    [SerializeField] private TMP_Text beadsText;
    [SerializeField] private TMP_Text currentLevelText;
    [SerializeField] private TMP_Text nextLevelText;
    [SerializeField] private GameObject currentDamagePanel;
    [SerializeField] private GameObject nextDamagePanel;
    [SerializeField] private TMP_Text currentDamageText;
    [SerializeField] private TMP_Text nextDamageText;
    [SerializeField] private TMP_Text successRateText;
    [SerializeField] private TMP_Text SkillInfo;
    [SerializeField] private TMP_Text NextSkillInfo;


    [Header("강화 결과 UI")]
    [SerializeField] private GameObject Success;
    [SerializeField] private GameObject Fail;

    [Header("강화 항목 이미지")]
    [SerializeField] private Image selectedUpgradeImage;
    [SerializeField] private Image skillRangeImage;
    [SerializeField] private List<Sprite> upgradeSprites = new List<Sprite>();

    // null이면 아직 강화할 항목을 선택하지 않은 상태야.
    private UpgradeType? selectedUpgrade;
    private Coroutine enchantResultRoutine;
    private WeaponSkillInfo[] weaponRangePreviews;

    private void Awake()
    {
        if (skillRangeImage != null)
            weaponRangePreviews = skillRangeImage.GetComponents<WeaponSkillInfo>();
    }

    private void OnEnable()
    {
        UpdateBeadsText(GameSession.Beads);
        GameSession.BeadsChanged += UpdateBeadsText;
    }

    private void OnDisable()
    {
        GameSession.BeadsChanged -= UpdateBeadsText;
    }

    private void UpdateBeadsText(int balance)
    {
        if (beadsText != null)
            beadsText.text = $"{balance}";

        RefreshUpgradeInfo();
        RefreshEnchantButton();
    }

    public void PushPlus()
    {
        Plus.SetActive(false);
        ChoiceEnchant.SetActive(true);
    }

    public void PushSword() => SelectUpgrade(UpgradeType.Sword, "사시미 검");
    public void PushSpear() => SelectUpgrade(UpgradeType.Spear, "개쩌는 나무");
    public void PushGun() => SelectUpgrade(UpgradeType.Gun, "복어 발사기");
    public void PushMagic() => SelectUpgrade(UpgradeType.Magic, "익스플로전");
    public void PushHealth() => SelectUpgrade(UpgradeType.Health, "체력");
    public void PushMoveRange() => SelectUpgrade(UpgradeType.MoveRange, "이동력");

    private void SelectUpgrade(UpgradeType type, string displayName)
    {
        selectedUpgrade = type;
        EnchantName.text = displayName;

        if (selectedUpgradeImage != null)
        {
            int UpgradeType = (int)type;
            Sprite sprite;

            if (UpgradeType >= 0 && UpgradeType < upgradeSprites.Count)
            {
                sprite = upgradeSprites[UpgradeType];
            }
            else
            {
                sprite = null;
            }

            selectedUpgradeImage.sprite = sprite;
            selectedUpgradeImage.enabled = sprite != null;
        }

        RefreshUpgradeInfo();
        SellectedItem.SetActive(true);
        RefreshEnchantButton();
    }

    private void RefreshUpgradeInfo()
    {
        if (!selectedUpgrade.HasValue || upgrade == null)
            return;

        UpgradeType type = selectedUpgrade.Value;
        int level = GameSession.GetUpgradeLevel(type);
        int maxLevel = upgrade.GetMaxLevel(type);
        bool hasNext = upgrade.TryGetUpgradeInfo(type, level, out int cost, out int chance);
        RefreshSkillRange(type, level);

        bool showDamage = type != UpgradeType.Health && type != UpgradeType.MoveRange;
        if (currentDamagePanel != null)
            currentDamagePanel.SetActive(showDamage);
        if (nextDamagePanel != null)
            nextDamagePanel.SetActive(showDamage);

        WeaponData currentWeapon = WeaponDatabase.Get($"{type}_{level}");
        WeaponData nextWeapon = hasNext ? WeaponDatabase.Get($"{type}_{level + 1}") : null;
        if (currentDamageText != null)
            currentDamageText.text = $"현재 데미지 \n{WeaponSkillInfo.FormatDamage(currentWeapon)}";
        if (nextDamageText != null)
            nextDamageText.text = $"다음 데미지 \n{WeaponSkillInfo.FormatDamage(nextWeapon)}";

        if (currentLevelText != null)
            if (level == 0)
                currentLevelText.text = "기본";
            else
                currentLevelText.text = $"{level}강";
        if (nextLevelText != null)
            nextLevelText.text = hasNext ? $"{level + 1}강"
                : maxLevel > 0 && level >= maxLevel ? "최대 강화" : "강화 정보 없음";
        if (successRateText != null)
            successRateText.text = hasNext ? $"성공 확률 {chance}% \n 소비 구슬 : {cost}" : "성공 확률 -";
        if (successRateText != null && hasNext && level >= GameSession.GetUnlockedUpgradeLevel(type))
            successRateText.text = "스테이지를 클리어하면 강화할 수 있어요";
        if (NextSkillInfo != null)
            NextSkillInfo.text = hasNext ? "다음 강화 효과" : "최대 강화";
        if (SkillInfo != null)
        {
            switch (type)
            {
                case UpgradeType.Health:
                    CharacterData playerData = CharacterDatabase.Get(CharacterDatabase.PlayerKey);
                    int currentMaxHp = GameSession.GetPlayerMaxHp(playerData, 10);
                    int nextMaxHp = Upgrade.GetPlayerMaxHp(playerData, 10, level + 1);

                    SkillInfo.text = hasNext ? $"최대 체력을 {nextMaxHp - currentMaxHp}증가 시킵니다. (현재 최대 체력 {currentMaxHp})" : $"현재 최대 체력 {currentMaxHp}"; // 체력 설명
                    break;

                case UpgradeType.MoveRange:
                    SkillInfo.text = hasNext ? "최대 이동 가능 칸 수를 1 증가시킵니다. \n (현재 최대 이동 가능 칸 수 1칸)" : "현재 최대 이동 가능 칸 수 2칸"; // 이동력 설명
                    break;

                default:
                    WeaponData weapon = hasNext ? nextWeapon : currentWeapon;
                    if (weapon != null)
                        SkillInfo.text = weapon.weaponText;
                    else
                        SkillInfo.text = "";
                    break;
            }
        }
    }

    private void RefreshSkillRange(UpgradeType type, int level)
    {
        if (skillRangeImage == null || weaponRangePreviews == null)
            return;

        Sprite sprite = null;
        foreach (WeaponSkillInfo preview in weaponRangePreviews)
        {
            if (preview.WeaponType == type)
            {
                sprite = preview.GetRangeSprite(level);
                break;
            }
        }

        skillRangeImage.sprite = sprite;
        skillRangeImage.enabled = sprite != null;
    }

    private void RefreshEnchantButton()
    {
        if (enchantButton == null)
            return;

        bool canEnchant = upgrade != null &&
            selectedUpgrade.HasValue &&
            GameSession.GetUpgradeLevel(selectedUpgrade.Value) <
            upgrade.GetMaxLevel(selectedUpgrade.Value);

        enchantButton.interactable = canEnchant;
    }

    public void PushEnchant()
    {
        // 항목을 선택하기 전이나 결과창이 떠 있는 동안에는 시도를 막음
        if (!selectedUpgrade.HasValue || enchantResultRoutine != null)
            return;

        if (upgrade == null)
        {
            Debug.LogError("EnchantManager에 Upgrade 컴포넌트를 연결해 주세요.", this);
            return;
        }

        // 선택한 항목으로 강화 1회를 요청
        UpgradeType type = selectedUpgrade.Value;
        if (GameSession.GetUpgradeLevel(type) >= upgrade.GetMaxLevel(type))
        {
            RefreshEnchantButton();
            return;
        }

        UpgradeResult result = upgrade.TryUpgrade(type);
        RefreshUpgradeInfo();
        RefreshEnchantButton();

        switch (result)
        {
            case UpgradeResult.Locked:
                int targetLevel = GameSession.GetUpgradeLevel(type) + 1;
                int requiredStage = GameSession.GetRequiredStageForUpgrade(type, targetLevel);
                string message = requiredStage > 0
                    ? $"{requiredStage}스테이지를 먼저 클리어해 주세요"
                    : "스테이지를 클리어하면 강화할 수 있어요";
                UiJuice.Toast(message);
                break;

            case UpgradeResult.Success:
            case UpgradeResult.Failed:
                GameSound.Play("Upgrade");
                enchantResultRoutine = StartCoroutine(
                    ShowEnchantResult(result == UpgradeResult.Success));
                break;

            case UpgradeResult.NotEnoughBeads:
                UiJuice.Toast("구슬이 부족해요");
                break;

            case UpgradeResult.MaxLevel:
                UiJuice.Toast("이미 최대 강화예요");
                break;

            case UpgradeResult.InvalidRule:
                Debug.LogWarning("강화룰 비어있음.", this);
                break;

            case UpgradeResult.SaveFailed:
                Debug.LogError("세이브 실패.", this);
                break;
        }
    }

    private IEnumerator ShowEnchantResult(bool succeeded)
    {
        // 성공 또는 실패 창을 3초 동안 표시
        Success.SetActive(succeeded);
        Fail.SetActive(!succeeded);

        // 손맛: 성공은 톡 튀며 등장, 실패는 덜덜
        if (succeeded)
        {
            UiJuice.PopIn(Success.transform);
            UiJuice.FlashImage(selectedUpgradeImage, new Color(1f, 0.95f, 0.5f), 0.5f); // 무기 그림 노랗게 번쩍
            UiJuice.Punch(selectedUpgradeImage, 0.35f);                             // 크게 톡
            UiJuice.Punch(currentLevelText, 0.4f);
        }
        else
        {
            // 실패는 살짝만 (너무 과격하다고 해서 줄임): 창 조금 흔들기 + 무기 그림 살짝 회색
            UiJuice.Shake(Fail.transform, 8f);
            UiJuice.Shake(selectedUpgradeImage, 4f);
            UiJuice.FlashImage(selectedUpgradeImage, new Color(0.6f, 0.6f, 0.6f), 0.6f);
        }

        // 클릭하면 바로 닫힘 (안 누르면 3초 뒤 닫힘). 닫히면 바로 다시 강화 가능
        yield return null; // 강화 버튼 누른 그 클릭은 빼고
        float time = 0f;

        while (time < 3f)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                break;

            time += Time.unscaledDeltaTime;
            yield return null;
        }

        Success.SetActive(false);
        Fail.SetActive(false);
        enchantResultRoutine = null;
    }
}
