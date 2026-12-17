// 공격 칸 하나: 기준점에서 얼마나 떨어졌는지 + 데미지

using System;
using System.Text.RegularExpressions;
using UnityEngine;

// 공격 범위 한 칸 + 그 칸의 데미지
// 시트에는 "(x,y):데미지" (예: "(-1,1):3 | (0,1):5")
[Serializable]
public struct AttackCell : ISheetCell
{
    [Tooltip("플레이어 기준 칸")]
    public Vector2Int cell;
    [Tooltip("이 칸의 데미지")]
    public int damage;

    // 방향 번호(0 위, 1 아래, 2 오른쪽, 3 왼쪽)를 칸 방향으로
    public static Vector2Int Direction(int index)
    {
        switch (index)
        {
            case 1: return Vector2Int.down;
            case 2: return Vector2Int.right;
            case 3: return Vector2Int.left;
            default: return Vector2Int.up;
        }
    }

    // 무기, 적 스킬은 위 방향 기준으로 저장돼 있어서 방향대로 돌림 (미리보기, 적 AI, 데미지 다 이거 씀)
    public Vector2Int RotatedOffset(Vector2Int direction)
    {
        if (direction == Vector2Int.down)
        {
            return new Vector2Int(-cell.x, -cell.y);
        }
        if (direction == Vector2Int.right)
        {
            return new Vector2Int(cell.y, -cell.x);
        }
        if (direction == Vector2Int.left)
        {
            return new Vector2Int(-cell.y, cell.x);
        }
        return cell;
    }

    private static Regex Format = new Regex(@"^\(?\s*(-?\d+)\s*,\s*(-?\d+)\s*\)?\s*:\s*(-?\d+)$");

    public bool TryParse(string text, out string error)
    {
        Match m = Format.Match(text.Trim());

        if (!m.Success)
        {
            error = $"'{text.Trim()}'는 공격 칸이 아님. \"(-1,1):3\"처럼 적어주세요";
            return false;
        }

        cell = new Vector2Int(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
        damage = int.Parse(m.Groups[3].Value);
        error = null;
        return true;
    }

    public string ToCellText()
    {
        return $"({cell.x},{cell.y}):{damage}";
    }
}
