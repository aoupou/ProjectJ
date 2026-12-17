// 테스트 창 나머지 탭이랑 단축키. 밸런스 설정 묶음(A/B/C)은 게임 끄면 사라짐

using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

// 테스트 창 기획용 탭 (TestPanel.cs랑 같은 클래스, 파일만 나눔)
//  밸런스: 무기·강화·아이템·적·적 스킬·오브젝트 숫자 바꾸기
//  상황: 판 클릭으로 플레이어·적 옮기기, 오브젝트 놓기·지우기, HP 정하기, 적 행동 고정
//  기록: 판마다 턴 수·피해·무기·아이템 → 복사
//  편의: 게임 속도, 턴 넘기기, 바로 승리·패배, 설정 묶음 A/B/C
// 근데 GameSession 쓰는 건 저장 파일에도 들어감
public partial class TestPanel
{
    // ===== 플레이 시작할 때 테스트 값 전부 처음으로 (도메인 리로드 꺼져서 직접) =====

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetTestValues()
    {
        Upgrade.TestRules.Clear();
        EnemyAi.TestStayStill = false;
        EnemyAi.TestNoAttack = false;
        EnemyAi.TestOnlySkill = null;
        Battle.TestAlwaysHit = false;
        BattlePreview.TestBlockInput = false;
        JuiceSettings.ResetAll();
        JuiceSettings.gameSpeed = 1f;
        SfxPlayer.sfxVolume = 1f;
        SfxPlayer.groupVolumes.Clear();
        BattleRecord.Clear();
        presets = new Preset[3];
    }

    // ===== 공통 =====

    Rect panelRect;      // 테스트 창 자리 (GUI 단위) - 판 클릭이 창 위면 무시
    float panelScale = 1f;

    bool MouseOnPanel()
    {
        Vector2 mouse = Mouse.current.position.ReadValue();
        Vector2 gui = new Vector2(mouse.x, Screen.height - mouse.y) / panelScale;
        return panelRect.Contains(gui) || new Rect(10, 10, 80, 30).Contains(gui);
    }

    // 정수 한 줄: 이름 [-] 슬라이더 [+] 숫자
    int IntRow(string label, int value, int min, int max)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(280));

        if (GUILayout.Button("-", GUILayout.Width(30)))
        {
            value--;
        }

        value = Mathf.RoundToInt(GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(240)));

        if (GUILayout.Button("+", GUILayout.Width(30)))
        {
            value++;
        }

        value = Mathf.Clamp(value, min, max);
        GUILayout.Label(value.ToString(), GUILayout.Width(60));
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        return value;
    }

    // 에셋 숫자 바꾸기: 바뀌면 원래 값 먼저 적어 둠 (BalanceBackup)
    int Edit(ScriptableObject owner, string label, int value, int min, int max)
    {
        int newValue = IntRow(label, value, min, max);

        if (newValue != value)
        {
            BalanceBackup.Keep(owner);
        }

        return newValue;
    }

    // ===== 밸런스 =====

    int balanceTab;
    string[] balanceNames = { "무기", "강화", "아이템", "적", "적 스킬", "오브젝트" };
    int weaponIndex;
    int itemIndex;
    int enemyIndex;
    int skillIndex;
    int objectIndex;
    int gridMode; // 칸 그림 누르면: 0 칸 켜기/끄기, 1 피해 +1, 2 피해 -1
    string[] gridModeNames = { "칸 켜기/끄기", "피해 +1", "피해 -1" };

    void BalanceTab()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("전부 원래대로", GUILayout.Width(150)))
        {
            BalanceBackup.RestoreAll();
            Upgrade.TestRules.Clear();
        }

        if (GUILayout.Button("이 탭 값 복사 (기획서용)", GUILayout.Width(230)))
        {
            copiedText = BalanceText();
            GUIUtility.systemCopyBuffer = copiedText;
        }

        GUILayout.Label("  바꾸면 바로 적용 (이번 플레이 동안만). 바꾼 에셋 " + BalanceBackup.Count + "개");
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        balanceTab = GUILayout.Toolbar(balanceTab, balanceNames, GUILayout.Height(28));
        GUILayout.Space(6);

        if (balanceTab == 0)
        {
            WeaponBalance();
        }
        else if (balanceTab == 1)
        {
            UpgradeBalance();
        }
        else if (balanceTab == 2)
        {
            ItemBalance();
        }
        else if (balanceTab == 3)
        {
            EnemyBalance();
        }
        else if (balanceTab == 4)
        {
            SkillBalance();
        }
        else
        {
            ObjectBalance();
        }

        if (copiedText != "")
        {
            GUILayout.TextArea(copiedText);
        }
    }

    List<WeaponData> Weapons()
    {
        List<WeaponData> list = new List<WeaponData>(WeaponDatabase.All);
        list.Sort(CompareName);
        return list;
    }

    List<CharacterData> Enemies()
    {
        List<CharacterData> list = new List<CharacterData>(Resources.LoadAll<CharacterData>("Characters"));
        list.Sort(CompareName);
        return list;
    }

    List<EnemySkillData> AllSkills()
    {
        List<EnemySkillData> list = new List<EnemySkillData>(EnemySkillDatabase.All);
        list.Sort(CompareSkillName);
        return list;
    }

    List<MapObjectData> MapObjects()
    {
        return new List<MapObjectData>(Resources.LoadAll<MapObjectData>("MapObjects"));
    }

    // 이름 순 정렬
    static int CompareName(Object a, Object b)
    {
        return string.Compare(a.name, b.name);
    }

    int CompareSkillName(EnemySkillData a, EnemySkillData b)
    {
        return string.Compare(SkillName(a), SkillName(b));
    }

    string SkillName(EnemySkillData skill)
    {
        string owner = "?";
        if (skill.owner != null)
        {
            owner = skill.owner.name;
        }
        return owner + " / " + skill.name;
    }

    string[] Names<T>(List<T> list) where T : Object
    {
        string[] names = new string[list.Count];

        for (int i = 0; i < list.Count; i++)
        {
            names[i] = list[i].name;
        }

        return names;
    }

    void WeaponBalance()
    {
        List<WeaponData> weapons = Weapons();

        if (weapons.Count == 0)
        {
            return;
        }

        weaponIndex = Mathf.Clamp(GUILayout.SelectionGrid(weaponIndex, Names(weapons), 6), 0, weapons.Count - 1);
        WeaponData weapon = weapons[weaponIndex];

        GUILayout.Label(weapon.name + " (" + weapon.displayName + ")");
        weapon.hitP = Edit(weapon, "명중률 %", weapon.hitP, 0, 100);

        for (int i = 0; i < weapon.weaponEffects.Count; i++)
        {
            WeaponEffect effect = weapon.weaponEffects[i];
            effect.value = Edit(weapon, "효과: " + effect.effectType, effect.value, 0, 100);
            weapon.weaponEffects[i] = effect;
        }

        string center = "나";
        string centerName = "플레이어";
        if (weapon.weaponType == WeaponType.Magic)
        {
            center = "◎"; // 마법은 누른 칸 기준
            centerName = "누른 칸";
        }
        GUILayout.Label("범위 (위쪽 = 공격 방향, " + center + " = " + centerName + ", 숫자 = 피해)");
        CellGrid(weapon, weapon.weaponRD, center);
    }

    // 칸 그림: 누르면 gridMode대로 칸 켜기/끄기, 피해 +1/-1
    void CellGrid(ScriptableObject owner, List<AttackCell> cells, string centerName)
    {
        gridMode = GUILayout.Toolbar(gridMode, gridModeNames, GUILayout.Width(420));

        int size = 3; // 가운데에서 몇 칸까지 그릴지 (칸이 더 멀면 늘림)

        foreach (AttackCell cell in cells)
        {
            size = Mathf.Max(size, Mathf.Max(Mathf.Abs(cell.cell.x), Mathf.Abs(cell.cell.y)) + 1);
        }

        size = Mathf.Min(size, 7);

        for (int y = size; y >= -size; y--)
        {
            GUILayout.BeginHorizontal();

            for (int x = -size; x <= size; x++)
            {
                Vector2Int here = new Vector2Int(x, y);
                // 이 칸이 공격 칸 목록 몇 번째인지 (없으면 -1)
                int index = -1;
                for (int i = 0; i < cells.Count; i++)
                {
                    if (cells[i].cell == here)
                    {
                        index = i;
                        break;
                    }
                }
                string label = "·";

                if (index >= 0)
                {
                    label = cells[index].damage.ToString();
                }
                else if (x == 0 && y == 0)
                {
                    label = centerName;
                }

                if (!GUILayout.Button(label, GUILayout.Width(34), GUILayout.Height(26)))
                {
                    continue;
                }

                BalanceBackup.Keep(owner);

                if (gridMode == 0)
                {
                    if (index >= 0)
                    {
                        cells.RemoveAt(index);
                    }
                    else
                    {
                        AttackCell newCell = new AttackCell();
                        newCell.cell = here;
                        newCell.damage = 1;
                        if (cells.Count > 0)
                        {
                            newCell.damage = cells[0].damage; // 다른 칸이랑 같은 데미지로
                        }
                        cells.Add(newCell);
                    }
                }
                else if (index >= 0)
                {
                    AttackCell changed = cells[index];
                    if (gridMode == 1)
                    {
                        changed.damage = changed.damage + 1;
                    }
                    else
                    {
                        changed.damage = changed.damage - 1;
                    }

                    if (changed.damage < 0)
                    {
                        changed.damage = 0;
                    }
                    cells[index] = changed;
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
    }

    void UpgradeBalance()
    {
        Upgrade upgrade = FindFirstObjectByType<Upgrade>();

        if (upgrade == null)
        {
            GUILayout.Label("대장간 씬에서만 바꿀 수 있어요 ('이동' 탭에서 대장간으로).");
            return;
        }

        for (int t = 0; t < upgradeTypes.Length; t++)
        {
            UpgradeType type = upgradeTypes[t];
            int count = upgrade.RuleCount(type);
            GUILayout.Label("[ " + upgradeNames[t] + " ] 지금 " + GameSession.GetUpgradeLevel(type) + "강");

            for (int level = 0; level < count; level++)
            {
                Vector2Int rule = upgrade.Rule(type, level);
                int cost = IntRow("  " + level + "강 → " + (level + 1) + "강 비용 (구슬)", rule.x, 1, 300);
                int chance = IntRow("  " + level + "강 → " + (level + 1) + "강 성공 %", rule.y, 0, 100);

                if (cost != rule.x || chance != rule.y)
                {
                    Upgrade.TestRules[type + "_" + level] = new Vector2Int(cost, chance);
                }
            }
        }
    }

    void ItemBalance()
    {
        List<ItemData> items = new List<ItemData>(ItemDatabase.All);

        if (items.Count == 0)
        {
            return;
        }

        string[] names = new string[items.Count];

        for (int i = 0; i < items.Count; i++)
        {
            names[i] = items[i].itemName;
        }

        itemIndex = Mathf.Clamp(GUILayout.SelectionGrid(itemIndex, names, 5), 0, items.Count - 1);
        ItemData item = items[itemIndex];

        GUILayout.Label(item.itemName + " (" + item.effectType + ")  설명: " + item.effectText);
        item.price = Edit(item, "가격 (구슬)", item.price, 0, 300);
        item.value = Edit(item, "효과 수치", item.value, 0, 30);
        item.duration = Edit(item, "지속 턴", item.duration, 0, 10);
        item.unlockStage = Edit(item, "상점에 나오는 스테이지", item.unlockStage, 0, 4);
        GUILayout.Label("  설명 글은 안 바뀌어요 (숫자 정하면 글도 같이 고쳐야 함)");
    }

    void EnemyBalance()
    {
        List<CharacterData> enemies = Enemies();

        if (enemies.Count == 0)
        {
            return;
        }

        enemyIndex = Mathf.Clamp(GUILayout.SelectionGrid(enemyIndex, Names(enemies), 4), 0, enemies.Count - 1);
        CharacterData enemy = enemies[enemyIndex];

        GUILayout.Label(enemy.name + " (" + enemy.displayName + ")");
        enemy.hp = Edit(enemy, "시작 HP", enemy.hp, 1, 60);
        enemy.maxHp = Edit(enemy, "최대 HP", enemy.maxHp, 0, 60);
        enemy.moveRange = Edit(enemy, "이동력", enemy.moveRange, 0, 8);
        enemy.aggression = Edit(enemy, "공격성 (0~100, 높을수록 공격)", enemy.aggression, 0, 100);
        enemy.distance = Edit(enemy, "좋아하는 거리 (칸)", enemy.distance, 0, 10);
        GUILayout.Label("  HP·이동력은 다음 전투부터, 공격성·거리는 바로 (지금 판 HP는 '상황' 탭)");
    }

    void SkillBalance()
    {
        List<EnemySkillData> skills = AllSkills();

        if (skills.Count == 0)
        {
            return;
        }

        string[] names = new string[skills.Count];

        for (int i = 0; i < skills.Count; i++)
        {
            names[i] = SkillName(skills[i]);
        }

        skillIndex = Mathf.Clamp(GUILayout.SelectionGrid(skillIndex, names, 3), 0, skills.Count - 1);
        EnemySkillData skill = skills[skillIndex];

        GUILayout.Label(SkillName(skill) + " (" + skill.displayName + ")");
        skill.ATP = Edit(skill, "뽑힐 비중 (ATP)", skill.ATP, 0, 100);
        GUILayout.Label("범위 (위쪽 = 공격 방향, 적 = 적 자리, 숫자 = 피해)");
        CellGrid(skill, skill.skillRD, "적");
    }

    void ObjectBalance()
    {
        List<MapObjectData> list = MapObjects();

        if (list.Count == 0)
        {
            return;
        }

        objectIndex = Mathf.Clamp(GUILayout.SelectionGrid(objectIndex, Names(list), 7), 0, list.Count - 1);
        MapObjectData data = list[objectIndex];
        MapObjectType type = data.objectType;

        if (type == MapObjectType.Apple)
        {
            data.healAmount = Edit(data, "회복량", data.healAmount, 0, 10);
        }

        if (type == MapObjectType.Thumbtack)
        {
            data.immobilizeTurns = Edit(data, "못 움직이는 턴", data.immobilizeTurns, 1, 5);
        }

        if (type == MapObjectType.StickyGlue)
        {
            data.moveRangePenalty = Edit(data, "이동력 감소", data.moveRangePenalty, 0, 5);
            data.stickyLifetimeTurns = Edit(data, "지속 턴", data.stickyLifetimeTurns, 1, 5);
        }

        if (type == MapObjectType.PowderBarrel)
        {
            data.explosionRadius = Edit(data, "폭발 범위 (칸)", data.explosionRadius, 0, 3);
            data.explosionDamage = Edit(data, "폭발 피해", data.explosionDamage, 0, 10);
        }

        if (type == MapObjectType.PlasmaLaser)
        {
            data.laserContactDamage = Edit(data, "레이저 피해", data.laserContactDamage, 0, 10);
            bool startsOn = GUILayout.Toggle(data.laserStartsOn, " 처음에 켜져 있음 (다음 전투부터)");

            if (startsOn != data.laserStartsOn)
            {
                BalanceBackup.Keep(data);
                data.laserStartsOn = startsOn;
            }
        }

        if (type == MapObjectType.SupplyStation)
        {
            GUILayout.Label("보상 (하나가 랜덤으로 나옴)");

            for (int i = 0; i < data.supplyRewards.Count; i++)
            {
                SupplyReward reward = data.supplyRewards[i];
                reward.amount = Edit(data, "  " + reward.type, reward.amount, 0, 10);
                data.supplyRewards[i] = reward;
            }
        }

        if (type == MapObjectType.Wormhole)
        {
            GUILayout.Label("웜홀은 숫자가 없어요");
        }
    }

    string BalanceText() // 지금 고른 밸런스 탭 값 전부 (기획서용)
    {
        string text = "";

        if (balanceTab == 0)
        {
            foreach (WeaponData weapon in Weapons())
            {
                text += weapon.name + ": 명중 " + weapon.hitP + "%, 칸 " + weapon.weaponRD.Count + "개, 피해 ";

                foreach (AttackCell cell in weapon.weaponRD)
                {
                    text += "(" + cell.cell.x + "," + cell.cell.y + ")=" + cell.damage + " ";
                }

                foreach (WeaponEffect effect in weapon.weaponEffects)
                {
                    text += "/ " + effect.effectType + " " + effect.value + " ";
                }

                text += "\n";
            }
        }
        else if (balanceTab == 1)
        {
            Upgrade upgrade = FindFirstObjectByType<Upgrade>();

            if (upgrade == null)
            {
                return "대장간 씬에서 복사해 주세요";
            }

            for (int t = 0; t < upgradeTypes.Length; t++)
            {
                text += upgradeNames[t] + ": ";

                for (int level = 0; level < upgrade.RuleCount(upgradeTypes[t]); level++)
                {
                    Vector2Int rule = upgrade.Rule(upgradeTypes[t], level);
                    text += level + "→" + (level + 1) + "강 구슬 " + rule.x + " 성공 " + rule.y + "% / ";
                }

                text += "\n";
            }
        }
        else if (balanceTab == 2)
        {
            foreach (ItemData item in ItemDatabase.All)
            {
                text += item.itemName + ": 가격 " + item.price + ", 수치 " + item.value + ", 지속 " + item.duration + "턴, 스테이지 " + item.unlockStage + "\n";
            }
        }
        else if (balanceTab == 3)
        {
            foreach (CharacterData enemy in Enemies())
            {
                text += enemy.name + ": HP " + enemy.hp + "/" + enemy.maxHp + ", 이동력 " + enemy.moveRange + ", 공격성 " + enemy.aggression + ", 거리 " + enemy.distance + "\n";
            }
        }
        else if (balanceTab == 4)
        {
            foreach (EnemySkillData skill in AllSkills())
            {
                text += SkillName(skill) + ": ATP " + skill.ATP + ", 피해 ";

                foreach (AttackCell cell in skill.skillRD)
                {
                    text += "(" + cell.cell.x + "," + cell.cell.y + ")=" + cell.damage + " ";
                }

                text += "\n";
            }
        }
        else
        {
            foreach (MapObjectData data in MapObjects())
            {
                text += data.name + ": 사과 회복 " + data.healAmount + ", 압정 " + data.immobilizeTurns + "턴, 끈적이 -" + data.moveRangePenalty + " " + data.stickyLifetimeTurns + "턴, 화약통 범위 " + data.explosionRadius + " 피해 " + data.explosionDamage + ", 레이저 피해 " + data.laserContactDamage;

                foreach (SupplyReward reward in data.supplyRewards)
                {
                    text += ", 보급 " + reward.type + " " + reward.amount;
                }

                text += "\n";
            }
        }

        return text;
    }

    // ===== 상황 =====

    int clickMode; // 판 클릭: 0 끔, 1 플레이어 옮기기, 2 적 옮기기, 3 오브젝트 놓기, 4 오브젝트 지우기
    string[] clickModeNames = { "끔", "플레이어 옮기기", "적 옮기기", "오브젝트 놓기", "오브젝트 지우기" };
    int placeIndex;
    bool laserWaiting;      // 레이저: 발신기 칸 누름, 수신기 칸 기다리는 중
    Vector2Int laserStart;
    string boardMessage = "";

    void SituationTab(Battle battle)
    {
        if (battle == null)
        {
            GUILayout.Label("전투 씬에서만 써요. '이동' 탭에서 스테이지로 가기.");
            return;
        }

        GUILayout.Label("[ 판 클릭 ] 고른 다음 판의 칸을 누르세요 (켜 있는 동안 게임 클릭은 막힘)");
        int newMode = GUILayout.Toolbar(clickMode, clickModeNames, GUILayout.Height(28));

        if (newMode != clickMode)
        {
            clickMode = newMode;
            laserWaiting = false;
            boardMessage = "";
        }

        if (clickMode == 3)
        {
            List<MapObjectData> list = MapObjects();

            if (list.Count > 0)
            {
                placeIndex = Mathf.Clamp(GUILayout.SelectionGrid(placeIndex, Names(list), 6), 0, list.Count - 1);
            }

            GUILayout.Label("  레이저는 발신기 칸 → 수신기 칸 (같은 줄) 순서로 두 번 누르기");
        }

        if (boardMessage != "")
        {
            GUILayout.Label("  " + boardMessage);
        }

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("지금 오브젝트 배치 복사", GUILayout.Width(230)) && battle.Objects != null)
        {
            copiedText = "[" + battle.BoardMap.MapName + " 배치]\n" + battle.Objects.TestPlacementText();
            GUIUtility.systemCopyBuffer = copiedText;
        }

        GUILayout.Label("  정한 배치를 복사해서 주면 그 스테이지 기본 배치로 넣을게요");
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Space(8);
        GUILayout.Label("[ HP ]");
        int playerHp = IntRow("플레이어 HP", battle.PlayerStats.CurrentHp, 0, battle.PlayerStats.MaxHp);

        if (playerHp != battle.PlayerStats.CurrentHp)
        {
            battle.TestSetHp(true, playerHp);
            BattleRecord.Resync(battle);
        }

        int enemyHp = IntRow("적 HP", battle.EnemyStats.CurrentHp, 0, battle.EnemyStats.MaxHp);

        if (enemyHp != battle.EnemyStats.CurrentHp)
        {
            battle.TestSetHp(false, enemyHp);
            BattleRecord.Resync(battle);
        }

        GUILayout.Space(8);
        GUILayout.Label("[ 행동 고정 ]");
        GUILayout.BeginHorizontal();
        Battle.TestAlwaysHit = GUILayout.Toggle(Battle.TestAlwaysHit, " 플레이어 항상 명중   ");
        EnemyAi.TestStayStill = GUILayout.Toggle(EnemyAi.TestStayStill, " 적 제자리   ");
        EnemyAi.TestNoAttack = GUILayout.Toggle(EnemyAi.TestNoAttack, " 적 공격 안 함");
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Label("적이 이 스킬만 쓰기 (닿을 때만 씀):");
        List<EnemySkillData> skills = new List<EnemySkillData>();

        if (battle.BoardMap.EnemyData != null)
        {
            skills = EnemySkillDatabase.OfOwner(battle.BoardMap.EnemyData);
        }

        string[] names = new string[skills.Count + 1];
        names[0] = "원래대로";
        int selected = 0;

        for (int i = 0; i < skills.Count; i++)
        {
            names[i + 1] = skills[i].name;

            if (skills[i] == EnemyAi.TestOnlySkill)
            {
                selected = i + 1;
            }
        }

        selected = GUILayout.SelectionGrid(selected, names, 4);
        if (selected == 0)
        {
            EnemyAi.TestOnlySkill = null; // 0번은 원래대로
        }
        else
        {
            EnemyAi.TestOnlySkill = skills[selected - 1];
        }
    }

    private static Key[] TestPanelCode = // 빌드에서 테스트 창 여는 키 (위위아래아래왼오왼오BA)
    {
        Key.UpArrow, Key.UpArrow, Key.DownArrow, Key.DownArrow,
        Key.LeftArrow, Key.RightArrow, Key.LeftArrow, Key.RightArrow,
        Key.A, Key.B
    };
    private int testPanelCodeIndex;

    private void CheckTestPanelShortcut()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (Application.isEditor)
        {
            if (keyboard.f1Key.wasPressedThisFrame)
            {
                open = !open;
            }
            return;
        }

        if (!keyboard[TestPanelCode[testPanelCodeIndex]].wasPressedThisFrame)
        {
            foreach (UnityEngine.InputSystem.Controls.KeyControl key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame)
                {
                    continue;
                }

                // 틀리면 처음부터 (첫 키 누른 거면 1부터)
                testPanelCodeIndex = 0;
                if (keyboard[TestPanelCode[0]].wasPressedThisFrame)
                {
                    testPanelCodeIndex = 1;
                }
                break;
            }
            return;
        }

        testPanelCodeIndex++;
        if (testPanelCodeIndex == TestPanelCode.Length)
        {
            open = !open;
            testPanelCodeIndex = 0;
        }
    }

    void Update()
    {
        CheckTestPanelShortcut();

        Battle battle = sceneBattle;
        BattleRecord.Watch(battle);

        BattlePreview.TestBlockInput = open && tab == 8 && clickMode != 0 && battle != null;

        if (!BattlePreview.TestBlockInput)
        {
            return;
        }

        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame || MouseOnPanel())
        {
            return;
        }

        BattlePreview preview = FindFirstObjectByType<BattlePreview>();

        if (preview == null || !preview.TryMouseTile(out int x, out int y))
        {
            return;
        }

        Vector2Int tile = new Vector2Int(x, y);
        string where = "(" + x + "," + y + ")";

        if (clickMode == 1)
        {
            if (battle.TestPlacePlayer(x, y))
            {
                boardMessage = "플레이어 → " + where;
            }
            else
            {
                boardMessage = "거기는 못 놔요 " + where;
            }
        }
        else if (clickMode == 2)
        {
            if (battle.TestPlaceEnemy(x, y))
            {
                boardMessage = "적 → " + where;
            }
            else
            {
                boardMessage = "거기는 못 놔요 " + where;
            }
        }
        else if (clickMode == 3)
        {
            List<MapObjectData> list = MapObjects();

            if (list.Count == 0 || battle.Objects == null)
            {
                return;
            }

            MapObjectData data = list[Mathf.Clamp(placeIndex, 0, list.Count - 1)];

            if (data.objectType == MapObjectType.PlasmaLaser && !laserWaiting)
            {
                laserWaiting = true;
                laserStart = tile;
                boardMessage = "레이저 발신기 " + where + " → 이제 수신기 칸 누르기";
                return;
            }

            Vector2Int start = tile;
            if (data.objectType == MapObjectType.PlasmaLaser)
            {
                start = laserStart; // 레이저는 처음 누른 칸이 발신기
            }
            laserWaiting = false;

            if (battle.Objects.TestAdd(data, start, tile))
            {
                boardMessage = data.name + " 놓음 " + where;
            }
            else
            {
                boardMessage = "거기는 못 놔요 " + where + " (빈 칸만, 레이저는 같은 줄)";
            }
        }
        else if (clickMode == 4)
        {
            if (battle.Objects != null && battle.Objects.TestRemove(tile))
            {
                boardMessage = "지움 " + where;
            }
            else
            {
                boardMessage = "그 칸엔 오브젝트가 없어요 " + where;
            }
        }
    }

    // ===== 기록 =====

    void RecordTab()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("기록 복사 (기획서용)", GUILayout.Width(200)))
        {
            copiedText = BattleRecord.AllText();
            GUIUtility.systemCopyBuffer = copiedText;
        }

        if (GUILayout.Button("기록 지우기", GUILayout.Width(130)))
        {
            BattleRecord.Finished.Clear();
        }

        GUILayout.Label("  판이 끝나면(클리어·게임오버·나감) 저절로 쌓여요. 게임 끄면 사라짐");
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Label("[ 지금 판 ]");

        if (BattleRecord.Current != null)
        {
            GUILayout.Label(BattleRecord.ToText(BattleRecord.Current));
        }
        else
        {
            GUILayout.Label("  (전투 중 아님)");
        }

        GUILayout.Label("[ 평균 ]");
        if (BattleRecord.Finished.Count > 0)
        {
            GUILayout.Label(BattleRecord.SummaryText());
        }
        else
        {
            GUILayout.Label("  (아직 끝난 판 없음)");
        }

        GUILayout.Label("[ 판마다 ]");

        for (int i = BattleRecord.Finished.Count - 1; i >= 0; i--)
        {
            GUILayout.Label(BattleRecord.ToText(BattleRecord.Finished[i]));
        }
    }

    // ===== 편의 =====

    float[] speeds = { 0.5f, 1f, 2f, 3f };
    string[] speedNames = { "0.5배 (연출 보기)", "1배", "2배", "3배 (반복 테스트)" };

    // 설정 묶음: 연출·소리·밸런스·강화 값을 통째로 기억 (이번 플레이 동안만)
    class Preset
    {
        public Dictionary<FieldInfo, object> juice = new Dictionary<FieldInfo, object>();
        public float volume;
        public Dictionary<string, float> sounds = new Dictionary<string, float>();
        public Dictionary<ScriptableObject, string> balance = new Dictionary<ScriptableObject, string>();
        public Dictionary<string, Vector2Int> rules = new Dictionary<string, Vector2Int>();
        public string time;
    }

    static Preset[] presets = new Preset[3];
    string[] presetNames = { "A", "B", "C" };

    void ToolTab(Battle battle)
    {
        GUILayout.Label("[ 게임 속도 ] 지금 " + JuiceSettings.gameSpeed + "배");
        int speedIndex = System.Array.IndexOf(speeds, JuiceSettings.gameSpeed);
        int newIndex = GUILayout.Toolbar(speedIndex, speedNames, GUILayout.Height(28));

        if (newIndex != speedIndex && newIndex >= 0)
        {
            JuiceSettings.gameSpeed = speeds[newIndex];
            Time.timeScale = JuiceSettings.gameSpeed;
        }

        GUILayout.Space(8);
        GUILayout.Label("[ 전투 ]");

        if (battle == null)
        {
            GUILayout.Label("  전투 씬에서만 써요");
        }
        else
        {
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("턴 넘기기 (적 차례로)", GUILayout.Width(220)))
            {
                battle.TestSkipTurn();
            }

            if (GUILayout.Button("바로 승리", GUILayout.Width(120)))
            {
                battle.TestKillEnemy();
            }

            if (GUILayout.Button("바로 패배", GUILayout.Width(120)))
            {
                battle.TestKillPlayer();
            }

            GUILayout.Label("  턴 넘기기는 행동 고르는 중일 때만");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(8);
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("만화 본 기록 지우기", GUILayout.Width(220)))
        {
            ComicPlayer.ResetSeen();
        }

        GUILayout.Label("  지우면 시작·스테이지 입장·클리어 만화가 다시 나와요");
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Space(8);
        GUILayout.Label("[ 설정 묶음 ] 연출·소리·밸런스·강화 값을 통째로 기억했다가 바꿔 끼우기 (예: A 쉬운 버전, B 어려운 버전). 게임 끄면 사라짐");

        for (int i = 0; i < presets.Length; i++)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("묶음 " + presetNames[i], GUILayout.Width(80));

            if (GUILayout.Button("지금 값 기억", GUILayout.Width(140)))
            {
                presets[i] = SavePreset();
            }

            if (GUILayout.Button("불러오기", GUILayout.Width(110)) && presets[i] != null)
            {
                LoadPreset(presets[i]);
            }

            if (presets[i] == null)
            {
                GUILayout.Label("  비어 있음");
            }
            else
            {
                GUILayout.Label("  " + presets[i].time + "에 기억함");
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
    }

    List<ScriptableObject> BalanceObjects() // 밸런스 탭에서 바꿀 수 있는 에셋 전부
    {
        List<ScriptableObject> list = new List<ScriptableObject>();

        foreach (WeaponData weapon in WeaponDatabase.All)
        {
            list.Add(weapon);
        }

        foreach (ItemData item in ItemDatabase.All)
        {
            list.Add(item);
        }

        foreach (CharacterData enemy in Enemies())
        {
            list.Add(enemy);
        }

        foreach (EnemySkillData skill in EnemySkillDatabase.All)
        {
            list.Add(skill);
        }

        foreach (MapObjectData data in MapObjects())
        {
            list.Add(data);
        }

        return list;
    }

    // 지금 설정 복사해둠 (LoadPreset으로 다시 불러옴)
    Preset SavePreset()
    {
        Preset preset = new Preset();

        foreach (FieldInfo field in JuiceSettings.Fields())
        {
            preset.juice[field] = field.GetValue(null);
        }

        preset.volume = SfxPlayer.sfxVolume;
        preset.sounds = new Dictionary<string, float>(SfxPlayer.groupVolumes);

        foreach (ScriptableObject data in BalanceObjects())
        {
            preset.balance[data] = JsonUtility.ToJson(data);
        }

        preset.rules = new Dictionary<string, Vector2Int>(Upgrade.TestRules);
        preset.time = System.DateTime.Now.ToString("HH:mm:ss");
        return preset;
    }

    void LoadPreset(Preset preset)
    {
        foreach (KeyValuePair<FieldInfo, object> pair in preset.juice)
        {
            pair.Key.SetValue(null, pair.Value);
        }

        Time.timeScale = JuiceSettings.gameSpeed;
        SfxPlayer.sfxVolume = preset.volume;
        SfxPlayer.groupVolumes = new Dictionary<string, float>(preset.sounds);

        foreach (KeyValuePair<ScriptableObject, string> pair in preset.balance)
        {
            if (pair.Key == null)
            {
                continue;
            }

            BalanceBackup.Keep(pair.Key);
            JsonUtility.FromJsonOverwrite(pair.Value, pair.Key);
        }

        Upgrade.TestRules = new Dictionary<string, Vector2Int>(preset.rules);
    }
}
