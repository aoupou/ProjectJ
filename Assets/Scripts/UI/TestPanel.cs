using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 플레이 테스트용 버튼 (에디터, 개발 빌드에서만 나옴)
// 씬에 안 붙여도 게임 시작하면 저절로 생김. F1 또는 왼쪽 위 "테스트" 버튼으로 열고 닫음
// 탭: 기본 / 강화 / 아이템 / 이동 / 전투 / 적 공격
public class TestPanel : MonoBehaviour
{
    bool open;
    int tab;
    int direction = -1; // 적 공격 방향: -1 플레이어 쪽, 0 위, 1 아래, 2 오른쪽, 3 왼쪽
    Vector2 scroll;
    float uiScale = 1.6f; // 창 전체 크기 배율 (화면 높이 1080 기준, 화면이 작으면 같이 작아짐)

    List<EnemySkillData> skills; // 스테이지 보스 스킬 전부 (보스 → 스킬 이름 순)

    string[] tabNames = { "기본", "강화", "아이템", "이동", "전투", "적 공격" };

    // 강화 종류별 이름과 최대 단계 (Upgrade.cs 기본 규칙 개수, 무기는 Resources/Weapons 에셋 개수와 같음)
    UpgradeType[] upgradeTypes = { UpgradeType.Sword, UpgradeType.Spear, UpgradeType.Gun, UpgradeType.Magic, UpgradeType.Health, UpgradeType.MoveRange };
    string[] upgradeNames = { "칼", "창", "총", "마법", "체력", "이동력" };
    int[] upgradeMax = { 4, 3, 2, 1, 3, 1 };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        if (!Debug.isDebugBuild)
            return;

        GameObject panel = new GameObject("TestPanel");
        panel.AddComponent<TestPanel>();
        DontDestroyOnLoad(panel);
    }

    void OnGUI()
    {
        // F1 키 (이 프로젝트는 새 Input System만 써서 Input.GetKeyDown 대신 GUI 이벤트로 받음)
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F1)
        {
            open = !open;
            Event.current.Use();
        }

        GUI.skin.button.fontSize = 16;
        GUI.skin.label.fontSize = 16;

        // 전부 scale배로 키워서 그림 (아래 숫자들은 키우기 전 크기)
        float scale = uiScale * Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float screenWidth = Screen.width / scale;
        float screenHeight = Screen.height / scale;

        if (GUI.Button(new Rect(10, 10, 80, 30), open ? "닫기" : "테스트"))
            open = !open;

        if (!open)
            return;

        float height = screenHeight * 0.5f; // 화면 아래 절반
        GUILayout.BeginArea(new Rect(10, screenHeight - height - 10, screenWidth - 20, height), GUI.skin.box);

        tab = GUILayout.Toolbar(tab, tabNames, GUILayout.Height(30));
        scroll = GUILayout.BeginScrollView(scroll);

        Battle battle = FindObjectOfType<Battle>();

        if (tab == 0)
            BasicTab();
        else if (tab == 1)
            UpgradeTab();
        else if (tab == 2)
            ItemTab();
        else if (tab == 3)
            MoveTab();
        else if (tab == 4)
            BattleTab(battle);
        else
            EnemyAttackTab(battle);

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // ===== 기본 =====

    void BasicTab()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("구슬: " + GameSession.Beads, GUILayout.Width(150));

        if (GUILayout.Button("+999", GUILayout.Width(90)))
            GameSession.AddBeads(999);

        if (GUILayout.Button("+100", GUILayout.Width(90)))
            GameSession.AddBeads(100);

        if (GUILayout.Button("0으로", GUILayout.Width(90)))
            GameSession.TrySpendBeads(GameSession.Beads);

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("전부 최대 (강화 만렙 + 구슬 999 + 아이템 3개씩)", GUILayout.Width(420)))
        {
            for (int i = 0; i < upgradeTypes.Length; i++)
                SetUpgrade(i, upgradeMax[i]);

            GameSession.AddBeads(999);
            AddAllItems(3);
        }

        if (GUILayout.Button("처음 상태로 (구슬·강화·아이템 초기화)", GUILayout.Width(330)))
        {
            GameSession.ResetForTest();
            Inventory.items.Clear();

            for (int i = 0; i < Inventory.equipSlots.Length; i++)
                Inventory.equipSlots[i] = null;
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
                SetUpgrade(i, level - 1);

            if (GUILayout.Button("+", GUILayout.Width(40)) && level < upgradeMax[i])
                SetUpgrade(i, level + 1);

            if (GUILayout.Button("0", GUILayout.Width(40)))
                SetUpgrade(i, 0);

            if (GUILayout.Button("최대", GUILayout.Width(60)))
                SetUpgrade(i, upgradeMax[i]);

            if (upgradeTypes[i] == UpgradeType.Magic)
                GUILayout.Label("  (마법 해금 = 1)");

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        GUILayout.Label("체력은 내릴 때 최대 HP가 안 줄어요. 줄이려면 기본 탭 '처음 상태로'.");
    }

    void SetUpgrade(int index, int level)
    {
        GameSession.SaveUpgradeResult(upgradeTypes[index], GameSession.Beads, level); // 구슬은 그대로
    }

    // ===== 아이템 =====

    void ItemTab()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("전부 +1", GUILayout.Width(100)))
            AddAllItems(1);

        if (GUILayout.Button("전부 비우기", GUILayout.Width(120)))
            Inventory.items.Clear();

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
                name = equipped.itemName.Replace("\n", " ");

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
                Inventory.DequipItem(slot);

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
                    TestEquip(item.name, slot);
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
            Inventory.ItemPlus(key);

        // 다른 칸에 같은 아이템 있으면 빼고, 이 칸도 비우고 낌 (EquipItem은 중복·빈칸 검사함)
        for (int i = 0; i < Inventory.equipSlots.Length; i++)
        {
            if (Inventory.equipSlots[i] == key)
                Inventory.DequipItem(i);
        }

        Inventory.DequipItem(slot);
        Inventory.EquipItem(key, slot);
        RefreshItemUi();
    }

    void RefreshItemUi() // 지금 씬의 아이템 화면 다시 그림
    {
        foreach (ItemManager manager in FindObjectsByType<ItemManager>(FindObjectsSortMode.None))
            manager.TestRefresh();

        foreach (EquipSlotDrop slotDrop in FindObjectsByType<EquipSlotDrop>(FindObjectsSortMode.None))
            slotDrop.ShowSlot();

        foreach (ReadyItemUI readyUi in FindObjectsByType<ReadyItemUI>(FindObjectsSortMode.None))
            readyUi.CheakInventory();
    }

    void AddAllItems(int amount)
    {
        foreach (ItemData item in ItemDatabase.All)
        {
            for (int i = 0; i < amount; i++)
                Inventory.ItemPlus(item.name);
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
                SceneManager.LoadScene(scenes[i]);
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
            battle.TestHealPlayer();

        if (GUILayout.Button("무적", GUILayout.Width(80)))
            battle.TestInvincible();

        if (GUILayout.Button("마도 스택 가득", GUILayout.Width(150)))
            battle.TestFillMagic();

        string followUpText = "검 추가공격 항상: 꺼짐";

        if (PlayerSkills.TestAlwaysFollowUp)
            followUpText = "검 추가공격 항상: 켜짐";

        if (GUILayout.Button(followUpText, GUILayout.Width(230)))
            PlayerSkills.TestAlwaysFollowUp = !PlayerSkills.TestAlwaysFollowUp;

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Label("추가공격 항상: 검이 적한테 맞으면 매번 청새치가 나감. 초밥은 검 4강일 때만 (전투당 2번).");

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("적 HP 1", GUILayout.Width(100)))
            battle.TestEnemyHpOne();

        if (GUILayout.Button("적 쓰러뜨리기 (클리어)", GUILayout.Width(220)))
            battle.TestKillEnemy();

        if (GUILayout.Button("플레이어 쓰러지기 (게임오버)", GUILayout.Width(260)))
            battle.TestKillPlayer();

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
                text = "[" + text + "]";

            if (GUILayout.Button(text, GUILayout.Width(110)))
                direction = i - 1;
        }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    void SkillButtons(Battle battle)
    {
        if (skills == null)
            LoadSkills();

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
                text = skill.name;

            if (GUILayout.Button(text, GUILayout.Width(170)))
                battle.TestEnemyAttack(skill, direction);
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
                continue;

            if (!skill.owner.name.StartsWith("Stage")) // aiTestSkill 같은 시험용은 뺌
                continue;

            skills.Add(skill);
        }

        // 보스 이름 → 스킬 이름 순으로 정렬 (같은 보스끼리 붙게)
        skills.Sort((a, b) =>
        {
            int byOwner = string.Compare(a.owner.name, b.owner.name);

            if (byOwner != 0)
                return byOwner;

            return string.Compare(a.name, b.name);
        });
    }
}
