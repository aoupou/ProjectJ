using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BattleShow : MonoBehaviour
{
    [SerializeField] SpriteAnimator spriteAnimator;
    [SerializeField] Battle battle;
    [SerializeField] Map map;
    [SerializeField] GameObject WeaponEffect;
    [SerializeField] GameObject Player;

    // 무기별 이펙트 크기 (1 = 씬에 놓은 크기 그대로, 2 = 두 배)
    [SerializeField] float swordSize = 1f;
    [SerializeField] float spearSize = 1f;
    [SerializeField] float gunSize = 1f;
    [SerializeField] float magicSize = 1f;

    Vector3 baseScale; // 씬에 놓은 이펙트 원래 크기

    private void Start()
    {
        baseScale = WeaponEffect.transform.localScale;

        // 공격 이펙트는 플레이어(7)·적(6)보다 위에 그림
        SpriteRenderer effectRenderer = WeaponEffect.GetComponent<SpriteRenderer>();
        if (effectRenderer != null)
            effectRenderer.sortingOrder = 10;
    }

    public void effectOn(WeaponData weapon, List<Vector2Int> attackTiles, Vector2Int direction, Vector2Int mouseTile)
    {
        Vector3 center = Player.transform.position;

        if (weapon.weaponType == WeaponType.Magic)
        {
            // 마법은 마우스 칸이 중심
            // 평균을 내면 모서리에서 맵 밖 칸이 빠져서 중심이 안쪽으로 밀림
            if (map.TryGetTileWorldPosition(mouseTile.x, mouseTile.y, out Vector3 mousePosition))
            {
                center = mousePosition;
            }
        }
        else
        {
            // 칼, 창, 총은 빨간 칸 위치의 평균
            Vector3 sum = Vector3.zero;
            int count = 0;

            foreach (Vector2Int tile in attackTiles)
            {
                if (map.TryGetTileWorldPosition(tile.x, tile.y, out Vector3 tilePosition))
                {
                    sum += tilePosition;
                    count++;
                }
            }

            if (count > 0)
            {
                center = sum / count;
            }
        }

        WeaponEffect.transform.position = new Vector3(center.x, center.y, WeaponEffect.transform.position.z);

        float angle = 0f;
        if (weapon.weaponType != WeaponType.Magic)
        {
            if (direction == Vector2Int.down)
            {
                angle = 180f;
            }
            else if (direction == Vector2Int.right)
            {
                angle = -90f;
            }
            else if (direction == Vector2Int.left)
            {
                angle = 90f;
            }
        }
        WeaponEffect.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        float size = GetSize(weapon.weaponType);
        WeaponEffect.transform.localScale = baseScale * size;

        StartCoroutine(WeaponeffectOn(weapon));
    }

    private IEnumerator WeaponeffectOn(WeaponData weapon)
    {
        WeaponEffect.gameObject.SetActive(true);

        string newWeapon = weapon.weaponType.ToString();
        spriteAnimator.SetState(newWeapon, true);

        yield return new WaitForSeconds(spriteAnimator.Duration);

        WeaponEffect.gameObject.SetActive(false);

        battle.FinishAnim(); 
    }

    // ===== 적 공격 이펙트 =====
    // Resources/Animations/EnemyEffectCollection 에 스킬 key 이름으로 이펙트 애니메이션을 넣어 둠
    // 이펙트 그림은 한 칸 = 400px (PPU 525) 으로 그려져 있어서, 맵 칸 크기에 맞게 키움

    [SerializeField] float enemyEffectTileSize = 0.762f; // 이펙트 그림에서 한 칸 크기 (400 / 525)

    GameObject enemyEffect;
    SpriteAnimator enemyEffectAnimator;

    public float EnemyEffectOn(EnemySkillData skill, int direction) // 이펙트 재생하고 걸리는 시간을 돌려줌 (이펙트 없으면 0)
    {
        if (enemyEffect == null)
        {
            MakeEnemyEffect();
        }

        if (enemyEffectAnimator == null || !enemyEffectAnimator.HasState(skill.name))
        {
            return 0f;
        }

        if (!map.TryGetEnemyWorldPosition(out Vector3 enemyPosition))
        {
            return 0f;
        }

        // 1. 공격 칸 상자의 가운데 (적이 위를 볼 때 기준, 칸 단위)
        int left = 100;
        int right = -100;
        int bottom = 100;
        int top = -100;

        foreach (AttackCell attackCell in skill.skillRD)
        {
            if (attackCell.cell.x < left)
            {
                left = attackCell.cell.x;
            }
            if (attackCell.cell.x > right)
            {
                right = attackCell.cell.x;
            }
            if (attackCell.cell.y < bottom)
            {
                bottom = attackCell.cell.y;
            }
            if (attackCell.cell.y > top)
            {
                top = attackCell.cell.y;
            }
        }

        Vector2 middle = new Vector2((left + right) / 2f, (bottom + top) / 2f);

        // 2. 공격 방향으로 돌리고 월드 위치로 바꿈
        middle = RotateMiddle(middle, direction);

        Vector3 position = enemyPosition;
        position.x += middle.x * map.TileWidthSize;
        position.y += middle.y * map.TileHeightSize;
        position.z = enemyEffect.transform.position.z;
        enemyEffect.transform.position = position;

        // 3. 회전: 공격 방향 - 그림이 원래 보고 있는 방향
        float angle = DirectionAngle(direction) - EnemyEffectArtAngle(skill.name);
        enemyEffect.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // 4. 크기: 그림 한 칸이 맵 한 칸이 되게
        float size = map.TileWidthSize / enemyEffectTileSize;
        enemyEffect.transform.localScale = new Vector3(size, size, 1f);

        enemyEffect.SetActive(true);
        enemyEffectAnimator.SetState(skill.name, true);
        float duration = enemyEffectAnimator.Duration;

        StartCoroutine(EnemyEffectOff(duration));
        return duration;
    }

    private void MakeEnemyEffect() // 적 이펙트 오브젝트를 코드로 만듦 (씬 안 건드림)
    {
        SpriteAnimationCollection collection = Resources.Load<SpriteAnimationCollection>("Animations/EnemyEffectCollection");

        if (collection == null)
        {
            Debug.LogWarning("Resources/Animations/EnemyEffectCollection 이 없음");
            return;
        }

        enemyEffect = new GameObject("EnemyEffect");

        SpriteRenderer effectRenderer = enemyEffect.AddComponent<SpriteRenderer>();
        effectRenderer.sortingLayerName = "Default";
        effectRenderer.sortingOrder = 10; // 플레이어(7)·적(6)보다 위

        enemyEffectAnimator = enemyEffect.AddComponent<SpriteAnimator>();
        enemyEffectAnimator.SetCollection(collection);

        enemyEffect.SetActive(false);
    }

    private IEnumerator EnemyEffectOff(float duration)
    {
        yield return new WaitForSeconds(duration);

        enemyEffect.SetActive(false);
    }

    private Vector2 RotateMiddle(Vector2 middle, int direction) // Battle.RotateCell과 같은 계산 (0 위, 1 아래, 2 오른쪽, 3 왼쪽)
    {
        if (direction == 1)
        {
            return new Vector2(-middle.x, -middle.y);
        }
        if (direction == 2)
        {
            return new Vector2(middle.y, -middle.x);
        }
        if (direction == 3)
        {
            return new Vector2(-middle.y, middle.x);
        }
        return middle;
    }

    private float DirectionAngle(int direction) // 위 0, 왼쪽 90, 아래 180, 오른쪽 -90
    {
        if (direction == 1)
        {
            return 180f;
        }
        if (direction == 2)
        {
            return -90f;
        }
        if (direction == 3)
        {
            return 90f;
        }
        return 0f;
    }

    private float EnemyEffectArtAngle(string skillKey) // 이펙트 그림이 원래 보고 있는 방향 (위 0, 왼쪽 90, 아래 180)
    {
        if (skillKey == "Linear_Slash") // 자가 아래로 뻗는 그림
        {
            return 180f;
        }
        if (skillKey.StartsWith("Ruler_Memory_1")) // 자가 왼쪽으로 뻗는 그림
        {
            return 90f;
        }
        if (skillKey.StartsWith("Ruler_Memory_2")) // 같은 그림을 대각선(오른쪽 위)으로
        {
            return 135f;
        }
        return 0f;
    }

    private float GetSize(WeaponType type)
    {
        if (type == WeaponType.Sword)
        {
            return swordSize;
        }
        if (type == WeaponType.Spear)
        {
            return spearSize;
        }
        if (type == WeaponType.Gun)
        {
            return gunSize;
        }
        return magicSize;
    }
}
