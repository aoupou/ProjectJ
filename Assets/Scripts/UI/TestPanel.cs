// 테스트 창 (F1). 구슬, 강화, 아이템, 초기화는 진짜 저장 파일에도 들어감

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 에디터에서는 F1 또는 테스트 버튼, 빌드에서는 ↑ ↑ ↓ ↓ ← → ← → A B 순서로 여는 테스트 패널.
// 탭: 기본 / 강화 / 아이템 / 이동 / 전투 / 적 공격 / 연출 / 밸런스 / 상황 / 기록 / 편의
public partial class TestPanel : MonoBehaviour // 기획용 탭(밸런스·상황·기록·편의)은 TestPanelPlan.cs
{
    // 씬 바뀌어도 안 없어짐. Battle은 씬 열릴 때 한 번만 찾음
    private Battle sceneBattle;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        sceneBattle = FindFirstObjectByType<Battle>();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        sceneBattle = FindFirstObjectByType<Battle>();
    }

    bool open;
    int tab;
    int direction = -1; // 적 공격 방향: -1 플레이어 쪽, 0 위, 1 아래, 2 오른쪽, 3 왼쪽
    Vector2 scroll;
    float uiScale = 1.6f; // 창 전체 크기 배율 (화면 높이 1080 기준, 화면이 작으면 같이 작아짐)

    List<EnemySkillData> skills; // 스테이지 보스 스킬 전부 (보스 → 스킬 이름 순)

    string[] tabNames = { "기본", "강화", "아이템", "이동", "전투", "적 공격", "연출", "밸런스", "상황", "기록", "편의" };
    string copiedText = ""; // 연출 탭: 방금 복사한 값 목록

    // 강화 종류별 이름과 최대 단계 (Upgrade.cs 기본 규칙 개수, 무기는 Resources/Weapons 에셋 개수와 같음)
    UpgradeType[] upgradeTypes = { UpgradeType.Sword, UpgradeType.Spear, UpgradeType.Gun, UpgradeType.Magic, UpgradeType.Health, UpgradeType.MoveRange };
    string[] upgradeNames = { "칼", "창", "총", "마법", "체력", "이동력" };
    int[] upgradeMax = { 4, 3, 2, 1, 3, 1 };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        

        GameObject panel = new GameObject("TestPanel");
        panel.AddComponent<TestPanel>();
        DontDestroyOnLoad(panel);
    }

    // 지금 탭 버튼들 그림
    void OnGUI()
    {
        if (!Application.isEditor && !open)
        {
            return;
        }

        GUI.skin.button.fontSize = 16;
        GUI.skin.label.fontSize = 16;

        // 전부 scale배로 키워서 그림 (아래 숫자들은 키우기 전 크기)
        float scale = uiScale * Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float screenWidth = Screen.width / scale;
        float screenHeight = Screen.height / scale;

        string buttonText = "테스트";
        if (open)
        {
            buttonText = "닫기";
        }

        if (GUI.Button(new Rect(10, 10, 80, 30), buttonText))
        {
            open = !open;
        }

        if (!open)
        {
            return;
        }

        float height = screenHeight * 0.5f; // 화면 아래 절반
        panelRect = new Rect(10, screenHeight - height - 10, screenWidth - 20, height);
        panelScale = scale;
        GUILayout.BeginArea(panelRect, GUI.skin.box);

        tab = GUILayout.Toolbar(tab, tabNames, GUILayout.Height(30));
        scroll = GUILayout.BeginScrollView(scroll);

        Battle battle = sceneBattle;

        if (tab == 0)
        {
            BasicTab();
        }
        else if (tab == 1)
        {
            UpgradeTab();
        }
        else if (tab == 2)
        {
            ItemTab();
        }
        else if (tab == 3)
        {
            MoveTab();
        }
        else if (tab == 4)
        {
            BattleTab(battle);
        }
        else if (tab == 5)
        {
            EnemyAttackTab(battle);
        }
        else if (tab == 6)
        {
            JuiceTab();
        }
        else if (tab == 7)
        {
            BalanceTab();
        }
        else if (tab == 8)
        {
            SituationTab(battle);
        }
        else if (tab == 9)
        {
            RecordTab();
        }
        else
        {
            ToolTab(battle);
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // ===== 기본 =====

    void BasicTab()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("구슬: " + GameSession.Beads, GUILayout.Width(150));

        if (GUILayout.Button("+999", GUILayout.Width(90)))
        {
            GameSession.AddBeads(999);
        }

        if (GUILayout.Button("+100", GUILayout.Width(90)))
        {
            GameSession.AddBeads(100);
        }

        if (GUILayout.Button("0으로", GUILayout.Width(90)))
        {
            GameSession.TrySpendBeads(GameSession.Beads);
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("전부 최대 (강화 만렙 + 구슬 999 + 아이템 3개씩)", GUILayout.Width(420)))
        {
            for (int i = 0; i < upgradeTypes.Length; i++)
            {
                SetUpgrade(i, upgradeMax[i]);
            }

            GameSession.AddBeads(999);
            AddAllItems(3);
        }

        if (GUILayout.Button("처음 상태로 (구슬·강화·아이템 초기화)", GUILayout.Width(330)))
        {
            GameSession.ResetForTest();
            for (int i = 0; i < Inventory.equipSlots.Length; i++)
            {
                Inventory.equipSlots[i] = null;
            }
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Label("강화·최대 HP·이동력은 다음 전투부터 적용돼요 (무기 단계는 바로 적용).");
    }

    // ===== 강화 =====

    void UpgradeTab()
    {
        for (int i = 0; i < upgradeTypes.Length; i++)
        {
            int level = GameSession.GetUpgradeLevel(upgradeTypes[i]);

            GUILayout.BeginHorizontal();
            GUILayout.Label(upgradeNames[i] + ": " + level + " / " + upgradeMax[i], GUILayout.Width(150));

            if (GUILayout.Button("-", GUILayout.Width(40)) && level > 0)
            {
                SetUpgrade(i, level - 1);
            }

            if (GUILayout.Button("+", GUILayout.Width(40)) && level < upgradeMax[i])
            {
                SetUpgrade(i, level + 1);
            }

            if (GUILayout.Button("0", GUILayout.Width(40)))
            {
                SetUpgrade(i, 0);
            }

            if (GUILayout.Button("최대", GUILayout.Width(60)))
            {
                SetUpgrade(i, upgradeMax[i]);
            }

            if (upgradeTypes[i] == UpgradeType.Magic)
            {
                GUILayout.Label("  (마법 해금 = 1)");
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        GUILayout.Label("체력은 내릴 때 최대 HP가 안 줄어요. 줄이려면 기본 탭 '처음 상태로'.");
    }

    // 강화 단계 바꾼 거 저장
    void SetUpgrade(int index, int level)
    {
        GameSession.SaveUpgradeResult(upgradeTypes[index], GameSession.Beads, level); // 구슬은 그대로
    }

    // ===== 연출 (손맛 숫자) =====
    // 플레이하면서 바로 바꿔 보고, 마음에 들면 "값 복사" → 기획서에 붙여 넣기

    void JuiceTab()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("기본값으로", GUILayout.Width(130)))
        {
            JuiceSettings.ResetAll();
            SfxPlayer.sfxVolume = 1f;
            SfxPlayer.groupVolumes.Clear();
        }



        if (GUILayout.Button("값 복사 (기획서용)", GUILayout.Width(180)))
        {
            copiedText = JuiceSettings.ToText();
            GUIUtility.systemCopyBuffer = copiedText;
        }

        GUILayout.Label("  바꾸면 바로 적용 (이번 플레이 동안만). 정한 값은 '값 복사'로");
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Label("[ 전투 - 맞을 때 ]");
        JuiceSettings.hitStopTime = Slider("히트스톱 보통 (초)", JuiceSettings.hitStopTime, 0f, 0.3f);
        JuiceSettings.bigHitStopTime = Slider("히트스톱 센 공격 (초)", JuiceSettings.bigHitStopTime, 0f, 0.5f);
        JuiceSettings.bigDamage = Mathf.RoundToInt(Slider("센 공격 기준 피해", JuiceSettings.bigDamage, 1f, 20f));
        JuiceSettings.shakeStrength = Slider("화면 흔들림 보통", JuiceSettings.shakeStrength, 0f, 0.4f);
        JuiceSettings.bigShakeStrength = Slider("화면 흔들림 센 공격", JuiceSettings.bigShakeStrength, 0f, 0.6f);
        JuiceSettings.shakeTime = Slider("흔들림 시간 (초)", JuiceSettings.shakeTime, 0.02f, 0.6f);
        JuiceSettings.flashTime = Slider("피격 번쩍 시간 (초)", JuiceSettings.flashTime, 0f, 0.5f);
        JuiceSettings.nudgeDistance = Slider("맞고 밀리는 거리 (칸)", JuiceSettings.nudgeDistance, 0f, 0.6f);

        GUILayout.Label("[ 전투 - 기타 ]");
        JuiceSettings.lowHpRate = Slider("HP 깜빡임 기준 (최대 HP 비율)", JuiceSettings.lowHpRate, 0f, 1f);
        JuiceSettings.defeatSlowScale = Slider("적 쓰러짐 슬로우 (배속)", JuiceSettings.defeatSlowScale, 0.05f, 1f);
        JuiceSettings.defeatTime = Slider("적 쓰러짐 시간 (초)", JuiceSettings.defeatTime, 0.1f, 3f);
        JuiceSettings.breathSize = Slider("숨쉬기 크기", JuiceSettings.breathSize, 0f, 0.1f);
        JuiceSettings.breathSpeed = Slider("숨쉬기 빠르기", JuiceSettings.breathSpeed, 0f, 8f);

        GUILayout.Label("[ 전투 - 칸 ]");
        JuiceSettings.hoverAlpha = Slider("마우스 칸 밝기", JuiceSettings.hoverAlpha, 0f, 1f);
        JuiceSettings.hoverDimAlpha = Slider("마우스 칸 밝기 (못 가는 칸)", JuiceSettings.hoverDimAlpha, 0f, 1f);
        JuiceSettings.clickRingSize = Slider("클릭 테두리 크기 (칸)", JuiceSettings.clickRingSize, 1f, 3f);
        JuiceSettings.clickRingTime = Slider("클릭 테두리 시간 (초)", JuiceSettings.clickRingTime, 0.05f, 1f);
        JuiceSettings.badClickTime = Slider("못 가는 칸 깜빡임 (초)", JuiceSettings.badClickTime, 0.05f, 1f);

        GUILayout.Label("[ 소리 ]");
        SfxPlayer.sfxVolume = Slider("효과음 전체 크기", SfxPlayer.sfxVolume, 0f, 1f);

        foreach (string group in SfxPlayer.GroupNames()) // 소리 종류별 + 들어보기 버튼
        {
            GUILayout.BeginHorizontal();
            float value = Slider("  " + group, SfxPlayer.GroupVolume(group), 0f, 2f);
            SfxPlayer.groupVolumes[group] = value;

            if (GUILayout.Button("▶", GUILayout.Width(40)))
            {
                SfxPlayer.Play(group, 1.5f);
            }

            GUILayout.EndHorizontal();
        }

        GUILayout.Label("[ UI ]");
        JuiceSettings.buttonHoverScale = Slider("버튼 올림 크기 (배)", JuiceSettings.buttonHoverScale, 1f, 1.3f);
        JuiceSettings.buttonPressScale = Slider("버튼 누름 크기 (배)", JuiceSettings.buttonPressScale, 0.7f, 1f);
        JuiceSettings.buttonReleaseScale = Slider("버튼 뗌 크기 (배)", JuiceSettings.buttonReleaseScale, 1f, 1.4f);
        JuiceSettings.fadeTime = Slider("화면 전환 페이드 (초)", JuiceSettings.fadeTime, 0.05f, 1.5f);
        JuiceSettings.popInTime = Slider("창 열림 시간 (초)", JuiceSettings.popInTime, 0.05f, 1f);
        JuiceSettings.toastTime = Slider("안내 쪽지 시간 (초)", JuiceSettings.toastTime, 0.5f, 4f);

        if (copiedText != "")
        {
            GUILayout.Label("복사됨 ↓ (기획서에 붙여 넣기)");
            GUILayout.TextArea(copiedText);
        }
    }

    float Slider(string label, float value, float min, float max) // 이름 + 슬라이더 + 숫자
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(280));
        value = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(300));
        value = Mathf.Round(value * 1000f) / 1000f; // 소수 셋째 자리까지
        GUILayout.Label(value.ToString(), GUILayout.Width(80));
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        return value;
    }

    // ===== 아이템 =====

    void ItemTab()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("전부 +1", GUILayout.Width(100)))
        {
            AddAllItems(1);
        }

        if (GUILayout.Button("전부 비우기", GUILayout.Width(120)))
        {
            GameSession.ClearItems();
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        // 한 줄에 4개씩
        int count = 0;
        GUILayout.BeginHorizontal();

        foreach (ItemData item in ItemDatabase.All)
        {
            string text = item.itemName + " (" + Inventory.ItemCount(item.name) + ")";

            if (GUILayout.Button(text, GUILayout.Width(200)))
            {
                Inventory.ItemPlus(item.name);
                RefreshItemUi();
            }

            count++;

            if (count % 4 == 0)
            {
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
            }
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Label("누르면 1개씩 늘어나요.");

        EquipArea();
    }

    // 장착: 칸 3개 보여주고, 아이템마다 1·2·3칸 버튼 (없는 아이템이면 1개 주고 낌)
    void EquipArea()
    {
        GUILayout.Space(10);
        GUILayout.Label("[ 장착 ]  (전투·준비화면에 바로 반영)");

        GUILayout.BeginHorizontal();

        for (int slot = 0; slot < Inventory.equipSlots.Length; slot++)
        {
            ItemData equipped = ItemDatabase.Get(Inventory.equipSlots[slot]);
            string name = "비어 있음";

            if (equipped != null)
            {
                name = equipped.itemName.Replace("\n", " ");
            }

            GUILayout.Label((slot + 1) + "칸: " + name, GUILayout.Width(220));

            if (GUILayout.Button("빼기", GUILayout.Width(60)))
            {
                Inventory.DequipItem(slot);
                RefreshItemUi();
            }
        }

        if (GUILayout.Button("전부 빼기", GUILayout.Width(110)))
        {
            for (int slot = 0; slot < Inventory.equipSlots.Length; slot++)
            {
                Inventory.DequipItem(slot);
            }

            RefreshItemUi();
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        // 아이템마다 [1][2][3] 칸 버튼, 한 줄에 2개씩
        int count = 0;
        GUILayout.BeginHorizontal();

        foreach (ItemData item in ItemDatabase.All)
        {
            GUILayout.Label(item.itemName.Replace("\n", " "), GUILayout.Width(170));

            for (int slot = 0; slot < Inventory.equipSlots.Length; slot++)
            {
                if (GUILayout.Button((slot + 1).ToString(), GUILayout.Width(40)))
                {
                    TestEquip(item.name, slot);
                }
            }

            GUILayout.Space(30);
            count++;

            if (count % 2 == 0)
            {
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
            }
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    void TestEquip(string key, int slot)
    {
        if (Inventory.ItemCount(key) == 0) // 없으면 1개 줌
        {
            Inventory.ItemPlus(key);
        }

        // 다른 칸에 같은 아이템 있으면 빼고, 이 칸도 비우고 낌 (EquipItem은 중복·빈칸 검사함)
        for (int i = 0; i < Inventory.equipSlots.Length; i++)
        {
            if (Inventory.equipSlots[i] == key)
            {
                Inventory.DequipItem(i);
            }
        }

        Inventory.DequipItem(slot);
        Inventory.EquipItem(key, slot);
        RefreshItemUi();
    }

    void RefreshItemUi() // 지금 씬의 아이템 화면 다시 그림
    {
        foreach (ItemManager manager in FindObjectsByType<ItemManager>(FindObjectsSortMode.None))
        {
            manager.TestRefresh();
        }

        foreach (EquipSlotDrop slotDrop in FindObjectsByType<EquipSlotDrop>(FindObjectsSortMode.None))
        {
            slotDrop.ShowSlot();
        }

        foreach (ReadyItemUI readyUi in FindObjectsByType<ReadyItemUI>(FindObjectsSortMode.None))
        {
            readyUi.CheakInventory();
        }
    }

    void AddAllItems(int amount)
    {
        foreach (ItemData item in ItemDatabase.All)
        {
            for (int i = 0; i < amount; i++)
            {
                Inventory.ItemPlus(item.name);
            }
        }
    }

    // ===== 이동 =====

    void MoveTab()
    {
        GUILayout.Label("지금 씬: " + SceneManager.GetActiveScene().name);

        GUILayout.BeginHorizontal();
        GUILayout.Label("전투 바로 가기:", GUILayout.Width(130));

        for (int stage = 1; stage <= 4; stage++)
        {
            if (GUILayout.Button(stage + "스테이지", GUILayout.Width(110)))
            {
                MapData map = Resources.Load<MapData>("Maps/Stg" + stage);
                GoToSTG.TestSetMap(map);
                SceneManager.LoadScene("SampleScene");
            }
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("화면 이동:", GUILayout.Width(130));

        string[] scenes = { "Title", "stage_choice", "shop", "Forge", "stg_CLR", "Game_Over" };
        string[] sceneNames = { "타이틀", "스테이지 선택", "상점", "대장간", "클리어", "게임오버" };

        for (int i = 0; i < scenes.Length; i++)
        {
            if (GUILayout.Button(sceneNames[i], GUILayout.Width(110)))
            {
                SceneManager.LoadScene(scenes[i]);
            }
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    // ===== 전투 =====

    void BattleTab(Battle battle)
    {
        if (battle == null)
        {
            GUILayout.Label("전투 씬에서만 써요. '이동' 탭에서 스테이지로 가기.");
            return;
        }

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("플레이어 HP 가득", GUILayout.Width(160)))
        {
            battle.TestHealPlayer();
        }

        if (GUILayout.Button("무적", GUILayout.Width(80)))
        {
            battle.TestInvincible();
        }

        if (GUILayout.Button("마도 스택 가득", GUILayout.Width(150)))
        {
            battle.TestFillMagic();
        }

        string followUpText = "검 추가공격 항상: 꺼짐";

        if (PlayerSkills.TestAlwaysFollowUp)
        {
            followUpText = "검 추가공격 항상: 켜짐";
        }

        if (GUILayout.Button(followUpText, GUILayout.Width(230)))
        {
            PlayerSkills.TestAlwaysFollowUp = !PlayerSkills.TestAlwaysFollowUp;
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Label("추가공격 항상: 검이 적한테 맞으면 매번 청새치가 나감. 초밥은 검 4강일 때만 (전투당 2번).");

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("적 HP 1", GUILayout.Width(100)))
        {
            battle.TestEnemyHpOne();
        }

        if (GUILayout.Button("적 쓰러뜨리기 (클리어)", GUILayout.Width(220)))
        {
            battle.TestKillEnemy();
        }

        if (GUILayout.Button("플레이어 쓰러지기 (게임오버)", GUILayout.Width(260)))
        {
            battle.TestKillPlayer();
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    // ===== 적 공격 =====

    void EnemyAttackTab(Battle battle)
    {
        if (battle == null)
        {
            GUILayout.Label("전투 씬에서만 써요. '이동' 탭에서 스테이지로 가기.");
            return;
        }

        GUILayout.Label("누르면 지금 적이 그 스킬로 공격하는 모습만 나와요 (데미지 없음). 다른 스테이지 스킬은 이펙트만 그 스킬 것.");

        DirectionButtons();
        SkillButtons(battle);
    }

    void DirectionButtons()
    {
        string[] names = { "플레이어 쪽", "위", "아래", "오른쪽", "왼쪽" };

        GUILayout.BeginHorizontal();
        GUILayout.Label("공격 방향:", GUILayout.Width(90));

        for (int i = 0; i < names.Length; i++)
        {
            string text = names[i];

            if (direction == i - 1)
            {
                text = "[" + text + "]";
            }

            if (GUILayout.Button(text, GUILayout.Width(110)))
            {
                direction = i - 1;
            }
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    void SkillButtons(Battle battle)
    {
        if (skills == null)
        {
            LoadSkills();
        }

        // 보스(owner)마다 한 줄
        CharacterData lastOwner = null;
        bool rowOpen = false;

        foreach (EnemySkillData skill in skills)
        {
            if (skill.owner != lastOwner)
            {
                if (rowOpen)
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                }

                GUILayout.BeginHorizontal();
                GUILayout.Label(skill.owner.displayName, GUILayout.Width(220));
                rowOpen = true;
                lastOwner = skill.owner;
            }

            string text = skill.displayName;

            if (text == "")
            {
                text = skill.name;
            }

            if (GUILayout.Button(text, GUILayout.Width(170)))
            {
                battle.TestEnemyAttack(skill, direction);
            }
        }

        if (rowOpen)
        {
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
    }

    void LoadSkills()
    {
        skills = new List<EnemySkillData>();

        foreach (EnemySkillData skill in EnemySkillDatabase.All)
        {
            if (skill.owner == null)
            {
                continue;
            }

            if (!skill.owner.name.StartsWith("Stage")) // aiTestSkill 같은 시험용은 뺌
            {
                continue;
            }

            skills.Add(skill);
        }

        // 보스 이름 → 스킬 이름 순으로 정렬 (같은 보스끼리 붙게)
        skills.Sort(CompareSkill);
    }

    static int CompareSkill(EnemySkillData a, EnemySkillData b)
    {
        int byOwner = string.Compare(a.owner.name, b.owner.name);

        if (byOwner != 0)
        {
            return byOwner;
        }

        return string.Compare(a.name, b.name);
    }
}
