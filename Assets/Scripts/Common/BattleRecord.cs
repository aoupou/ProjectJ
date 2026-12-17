// 전투 기록 (턴 수, 무기 쓴 횟수 등). 테스트 창 기록 탭에서 보여줌

using System.Collections.Generic;
using UnityEngine;

// 테스트 창 '기록' 탭: 한 판마다 턴 수, 준 피해, 받은 피해, 무기 사용, 쓴 아이템, 결과를 모음
// 피해는 HP가 줄어든 만큼으로 셈 (TestPanel.Update가 매 프레임 Watch를 부름)
// 이번 플레이 동안만 남음 (게임 끄면 사라짐) → '복사'로 기획서에
public static class BattleRecord
{
    public class Record
    {
        public Battle battle;
        public string stage;
        public int turns;
        public int dealt; // 준 피해
        public int taken; // 받은 피해
        public string result = "진행 중";
        public Dictionary<string, int> weapons = new Dictionary<string, int>();
        public List<string> items = new List<string>();
    }

    public static Record Current;
    public static List<Record> Finished = new List<Record>();

    static int lastPlayerHp;
    static int lastEnemyHp;

    public static void Clear()
    {
        Current = null;
        Finished.Clear();
    }

    public static void Turn()
    {
        if (Current != null)
        {
            Current.turns++;
        }
    }

    public static void Weapon(WeaponData weapon)
    {
        if (Current == null || weapon == null)
        {
            return;
        }

        string name = WeaponName(weapon.weaponType) + weapon.level + "강";
        int count;
        Current.weapons.TryGetValue(name, out count);
        Current.weapons[name] = count + 1;
    }

    public static void Item(ItemData item)
    {
        if (Current != null && item != null)
        {
            Current.items.Add(item.itemName);
        }
    }

    public static void Watch(Battle battle) // 매 프레임: 판 시작·끝 알아채고 HP 변화 셈
    {
        if (battle == null || battle.PlayerStats == null || battle.EnemyStats == null)
        {
            if (Current != null)
            {
                Finish();
            }

            return;
        }

        if (Current == null || Current.battle != battle)
        {
            if (Current != null)
            {
                Finish();
            }

            Current = new Record();
            Current.battle = battle;
            Current.stage = "?";
            if (battle.BoardMap != null)
            {
                Current.stage = battle.BoardMap.MapName;
            }
            Resync(battle);
            return;
        }

        int playerHp = battle.PlayerStats.CurrentHp;
        int enemyHp = battle.EnemyStats.CurrentHp;

        if (playerHp < lastPlayerHp)
        {
            Current.taken += lastPlayerHp - playerHp;
        }

        if (enemyHp < lastEnemyHp)
        {
            Current.dealt += lastEnemyHp - enemyHp;
        }

        lastPlayerHp = playerHp;
        lastEnemyHp = enemyHp;
    }

    public static void Resync(Battle battle) // 테스트 창에서 HP를 바로 바꿨을 때 피해로 안 세게
    {
        if (battle == null || battle.PlayerStats == null || battle.EnemyStats == null)
        {
            return;
        }

        lastPlayerHp = battle.PlayerStats.CurrentHp;
        lastEnemyHp = battle.EnemyStats.CurrentHp;
    }

    static void Finish() // 전투 씬이 끝남: 마지막 HP로 결과 정함
    {
        if (lastPlayerHp <= 0)
        {
            Current.result = "패배";
        }
        else if (lastEnemyHp <= 0)
        {
            Current.result = "승리";
        }
        else
        {
            Current.result = "중간에 나감";
        }

        Current.battle = null;
        Finished.Add(Current);
        Current = null;
    }

    public static string ToText(Record record)
    {
        string text = "[" + record.stage + "] " + record.result + " / " + record.turns + "턴 / 준 피해 " + record.dealt + " / 받은 피해 " + record.taken;

        string weapons = "";

        foreach (KeyValuePair<string, int> pair in record.weapons)
        {
            weapons += pair.Key + " " + pair.Value + "번, ";
        }

        if (weapons != "")
        {
            text += "\n    무기: " + weapons.TrimEnd(',', ' ');
        }

        if (record.items.Count > 0)
        {
            text += "\n    아이템: " + string.Join(", ", record.items);
        }

        return text;
    }

    public static string SummaryText() // 끝난 판들 평균 (스테이지별)
    {
        Dictionary<string, List<Record>> byStage = new Dictionary<string, List<Record>>();

        foreach (Record record in Finished)
        {
            if (!byStage.ContainsKey(record.stage))
            {
                byStage[record.stage] = new List<Record>();
            }

            byStage[record.stage].Add(record);
        }

        string text = "";

        foreach (KeyValuePair<string, List<Record>> pair in byStage)
        {
            int wins = 0;
            float turns = 0f;
            float dealt = 0f;
            float taken = 0f;

            foreach (Record record in pair.Value)
            {
                if (record.result == "승리")
                {
                    wins++;
                }

                turns += record.turns;
                dealt += record.dealt;
                taken += record.taken;
            }

            int count = pair.Value.Count;
            text += "[" + pair.Key + "] " + count + "판 / 승리 " + wins + "판 / 평균 " + (turns / count).ToString("0.#") + "턴, 준 피해 " + (dealt / count).ToString("0.#") + ", 받은 피해 " + (taken / count).ToString("0.#") + "\n";
        }

        return text;
    }

    public static string AllText() // 복사용: 평균 + 판마다
    {
        string text = "== 평균 ==\n" + SummaryText() + "\n== 판마다 ==\n";

        foreach (Record record in Finished)
        {
            text += ToText(record) + "\n";
        }

        return text;
    }

    public static string WeaponName(WeaponType type)
    {
        if (type == WeaponType.Sword)
        {
            return "칼";
        }

        if (type == WeaponType.Spear)
        {
            return "창";
        }

        if (type == WeaponType.Gun)
        {
            return "총";
        }

        return "마법";
    }
}
