// Battle.Start가 연결한 캐릭터와 타일의 상태를 읽어 마우스 아래 설명을 고른다.
// 실제 창은 아이템 설명과 같은 HoverTooltip을 사용한다.

using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class BattleTooltip : MonoBehaviour
{
    private Battle battle;
    private Map map;
    private BattlePortraits portraits;
    private PlayerSkills playerSkills;
    private BattleObjects objects;

    public void Setup(Battle owner, Map board, BattlePortraits faces, PlayerSkills skills)
    {
        battle = owner;
        map = board;
        portraits = faces;
        playerSkills = skills;
        objects = owner.Objects;
    }

    bool showingTip; // 내가 띄운 툴팁인지 (아이템 툴팁 안 건드리게)

    bool PickingTile() // 칸 고르는 중 (이동 칸, 공격 방향, 아이템 쓸 칸) → 툴팁 안 띄움
    {
        if (battle == null)
        {
            return false;
        }

        if (battle.CurrentStep == Battle.Battle_Step.SelectDirection || battle.CurrentStep == Battle.Battle_Step.SelectAttack)
        {
            return true;
        }

        return battle.Items != null && battle.Items.IsTargeting;
    }

    void OnDisable() // 전투 끝나서 꺼질 때 내가 띄운 툴팁 끄기
    {
        if (showingTip)
        {
            HoverTooltip.Hide(this);
            showingTip = false;
        }
    }

    // 캐릭터 상태가 우선이다. 칸을 고르는 중에는 바닥 오브젝트의 설명만 숨긴다.
    void Update()
    {
        string title;
        string body;

        if (battle != null && (TryGetCharacterStatusTooltip(out title, out body) ||
            (!PickingTile() && TryMouseObject(out title, out body))))
        {
            HoverTooltip.ShowObject(title, body, this);
            showingTip = true;
        }
        else if (showingTip)
        {
            HoverTooltip.Hide(this);
            showingTip = false;
        }
    }

    bool TryMouseObject(out string title, out string body)
    {
        title = "";
        body = "";

        Camera camera = Camera.main;

        if (Mouse.current == null || camera == null || map == null)
        {
            return false;
        }

        Vector3 mouse = camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        // 마우스가 어느 칸 위인지 (칸 가운데에서 반 칸 안쪽)
        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                if (!map.TryGetTileWorldPosition(x, y, out Vector3 center))
                {
                    continue;
                }

                if (Mathf.Abs(mouse.x - center.x) > map.TileWidthSize / 2f || Mathf.Abs(mouse.y - center.y) > map.TileHeightSize / 2f)
                {
                    continue;
                }

                return TryTileText(new Vector2Int(x, y), out title, out body);
            }
        }

        return false;
    }

    bool TryTileText(Vector2Int tile, out string title, out string body)
    {
        title = "";
        body = "";

        if (!objects.TryGetObjectInfo(tile, out MapObjectData data, out bool laserOn, out int healAmount))
            return false;

        if (data.objectType == MapObjectType.Apple)
        {
            title = "사과";
            body = $"밟으면 HP가 {healAmount} 회복됩니다.\n창 공격 시 일정 확률로 생성됩니다.";
        }
        else if (data.objectType == MapObjectType.SupplyStation)
        {
            title = "보급 스테이션";
            body = "밟으면 보급 효과 1개를 무작위로 획득합니다.\n(이동력, HP 회복, 최대 HP, 공격력, 아이템)";
        }
        else if (data.objectType == MapObjectType.Thumbtack)
        {
            title = "압정";
            body = "밟으면 " + data.immobilizeTurns + "턴 동안 고정됩니다.\n고정 중에는 일반 이동을 할 수 없습니다.";
        }
        else if (data.objectType == MapObjectType.StickyGlue)
        {
            title = "끈적이";
            body = "밟으면 이동력이 " + data.moveRangePenalty + " 감소합니다.\n" + data.stickyLifetimeTurns + "턴 뒤 사라집니다.";
        }
        else if (data.objectType == MapObjectType.Wormhole)
        {
            title = "웜홀";
            body = "플레이어나 적이 밟으면 무작위 칸으로 이동합니다.";
        }
        else if (data.objectType == MapObjectType.PowderBarrel)
        {
            int size = data.explosionRadius * 2 + 1;
            title = "화약통";
            body = "공격이 닿으면 폭발합니다.\n주변 " + size + "x" + size + " 칸에 " + data.explosionDamage + " 피해를 줍니다.";
        }
        else if (data.objectType == MapObjectType.PostIt)
        {
            title = "포스트잇";
            body = "플레이어만 이 칸을 통과할 수 있습니다.";
        }
        else if (data.objectType == MapObjectType.PlasmaLaser)
        {
            string state = laserOn ? "켜짐" : "꺼짐";
            title = "플라즈마 레이저 (" + state + ")";
            body = "켜져 있으면 가로질러 이동할 수 없고, 닿으면 " + data.laserContactDamage + " 피해를 받습니다.\n공격하면 켜짐/꺼짐이 전환됩니다.";
        }

        return title != "";
    }

    private bool TryGetCharacterStatusTooltip(out string title, out string body)
    {
        title = "";
        body = "";
        if (portraits == null || !portraits.TryGetHoveredCharacter(out bool isEnemy))
            return false;

        CharacterStats stats = isEnemy ? battle.EnemyStats : battle.PlayerStats;
        if (stats == null || stats.IsDead)
            return false;

        if (isEnemy)
        {
            string enemyName = map.EnemyData?.displayName;
            title = string.IsNullOrWhiteSpace(enemyName) ? "적 상태" : $"{enemyName} 상태";
        }
        else
        {
            title = "플레이어 상태";
        }

        var effects = new StringBuilder();
        if (stats.AccuracyBonus > 0)
            effects.AppendLine($"[버프] 명중률 +{stats.AccuracyBonus}%p · {stats.AccuracyTurns}턴");
        if (stats.IsInvincible)
            effects.AppendLine($"[버프] 무적 · {stats.InvincibilityTurns}턴");
        if (stats.BattleMaxHpBonus > 0)
            effects.AppendLine($"[버프] 최대 체력 +{stats.BattleMaxHpBonus}");

        if (isEnemy)
        {
            if (playerSkills.PoisonTurns > 0)
                effects.AppendLine($"[디버프] 독 · 턴당 피해 {playerSkills.PoisonDamage} · {playerSkills.PoisonTurns}턴");
        }
        else
        {
            if (battle.attackBonus > 0)
                effects.AppendLine($"[버프] 공격력 +{battle.attackBonus}");
            if (battle.moveBonus > 0)
                effects.AppendLine($"[버프] 이동력 +{battle.moveBonus}");
            if (objects.PinTurns > 0)
                effects.AppendLine($"[디버프] 이동 불가 · {objects.PinTurns}턴");
            if (objects.MovePenalty > 0)
                effects.AppendLine($"[디버프] 이동력 -{objects.MovePenalty} · {objects.GlueTurns}턴");
            if (playerSkills.MagicStacks > 0)
                effects.AppendLine($"마도 스택 {playerSkills.MagicStacks}/{PlayerSkills.RequiredMagicStacks}");
        }

        body = effects.Length > 0 ? effects.ToString().TrimEnd() : "활성 버프·디버프 없음";
        return true;
    }
}
