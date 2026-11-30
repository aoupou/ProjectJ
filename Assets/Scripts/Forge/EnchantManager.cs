using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnchantManager : MonoBehaviour
{
    [Header("강화 설정")]
    [SerializeField] private Upgrade upgrade;
    [SerializeField] private Button enchantButton;

    [Header("대장간 UI")]
    [SerializeField] private GameObject Plus;
    [SerializeField] private GameObject ChoiceEnchant;
    [SerializeField] private GameObject SellectedItem;
    [SerializeField] private TMP_Text EnchantName;
    [SerializeField] private TMP_Text beadsText;
    [SerializeField] private TMP_Text currentLevelText;
    [SerializeField] private TMP_Text nextLevelText;
    [SerializeField] private TMP_Text successRateText;

    [Header("강화 결과 UI")]
    [SerializeField] private GameObject Success;
    [SerializeField] private GameObject Fail;

    [Header("강화 항목 이미지")]
    [SerializeField] private Image selectedUpgradeImage;
    [SerializeField] private List<Sprite> upgradeSprites = new List<Sprite>();

    // null이면 아직 강화할 항목을 선택하지 않은 상태야.
    private UpgradeType? selectedUpgrade;
    private Coroutine enchantResultRoutine;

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

    public void PushSword() => SelectUpgrade(UpgradeType.Sword, " ");
    public void PushSpear() => SelectUpgrade(UpgradeType.Spear, " ");
    public void PushGun() => SelectUpgrade(UpgradeType.Gun, " ");
    public void PushMagic() => SelectUpgrade(UpgradeType.Magic, " ");
    public void PushHealth() => SelectUpgrade(UpgradeType.Health, " ");
    public void PushMoveRange() => SelectUpgrade(UpgradeType.MoveRange, " ");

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

        if (currentLevelText != null)
            currentLevelText.text = $"{level}강화";
        if (nextLevelText != null)
            nextLevelText.text = hasNext ? $"{level + 1}강화"
                : maxLevel > 0 && level >= maxLevel ? "최대 강화" : "강화 정보 없음";
        if (successRateText != null)
            successRateText.text = hasNext ? $"성공 확률 {chance}% \n 소비 구슬 : {cost}" : "성공 확률 -";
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
            case UpgradeResult.Success:
            case UpgradeResult.Failed:
                enchantResultRoutine = StartCoroutine(
                    ShowEnchantResult(result == UpgradeResult.Success));
                break;

            case UpgradeResult.NotEnoughBeads:
                Debug.Log("구슬 부족.", this);
                break;

            case UpgradeResult.MaxLevel:
                Debug.Log("최대 강화 단계.", this);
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

        yield return new WaitForSecondsRealtime(3f);

        Success.SetActive(false);
        Fail.SetActive(false);
        enchantResultRoutine = null;
    }
}
