// Battle이 확정한 공격 범위에 효과를 그린다. 플레이어 연출을 마치면 Battle.FinishAnim으로 진행을 돌려준다.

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

    // 두 번째 이펙트 크기: 그림 가로 = 무기 범위 가로 칸 수 × 이 배율
    [SerializeField] float sashimiSize = 1.4f; // 검 기본 공격 사시미
    [SerializeField] float marlinSize = 1.4f;  // 검 추가공격 청새치
    [SerializeField] float gunBurstSize = 1f;  // 복어 터지는 그림
    [SerializeField] float magicFitSize = 1f;      // 기본 마법 (십자 끝이 그림 끝까지 닿음)
    [SerializeField] float magicPlusFitSize = 1.18f; // 강화 마법 (1024px 중 867px만 그려져 있음)

    bool followUp; // 이번 공격 뒤에 청새치 추가공격 이펙트
    bool eatSushi; // 그 뒤에 초밥 먹는 연출

    public void SetFollowUp(bool followUpAttack, bool sushi) // Battle이 effectOn 전에 부름
    {
        followUp = followUpAttack;
        eatSushi = sushi;
    }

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

        float size = GetSize(weapon.weaponType) * LevelSize(weapon);
        WeaponEffect.transform.localScale = baseScale * size;

        StartCoroutine(WeaponeffectOn(weapon));
    }

    private void FitToRange(WeaponData weapon, float size) // 지금 그림 가로를 무기 범위 가로 칸 수에 맞춤 (위치·회전은 그대로)
    {
        SpriteRenderer effectRenderer = WeaponEffect.GetComponent<SpriteRenderer>();

        if (effectRenderer == null || effectRenderer.sprite == null)
        {
            return;
        }

        float spriteWidth = effectRenderer.sprite.bounds.size.x;
        float scale = RangeWidth(weapon) * map.TileWidthSize * size / spriteWidth;
        WeaponEffect.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private float LevelSize(WeaponData weapon) // 강화로 범위가 넓어진 만큼 이펙트도 키움 (0강 범위 = 1배)
    {
        WeaponData firstWeapon = WeaponDatabase.Get(weapon.weaponType + "_0");

        if (firstWeapon == null)
        {
            return 1f;
        }

        float widthSize = (float)RangeWidth(weapon) / RangeWidth(firstWeapon);
        float heightSize = (float)RangeHeight(weapon) / RangeHeight(firstWeapon);

        // 가로·세로 중 덜 늘어난 쪽에 맞춤 (범위 밖으로 안 넘치게)
        if (widthSize < heightSize)
        {
            return widthSize;
        }
        return heightSize;
    }

    private int RangeWidth(WeaponData weapon) // 범위 가로 칸 수
    {
        int left = 100;
        int right = -100;

        foreach (AttackCell attackCell in weapon.weaponRD)
        {
            if (attackCell.cell.x < left)
            {
                left = attackCell.cell.x;
            }
            if (attackCell.cell.x > right)
            {
                right = attackCell.cell.x;
            }
        }

        if (right < left) // 범위가 비어 있으면
        {
            return 1;
        }
        return right - left + 1;
    }

    private int RangeHeight(WeaponData weapon) // 범위 세로 칸 수
    {
        int bottom = 100;
        int top = -100;

        foreach (AttackCell attackCell in weapon.weaponRD)
        {
            if (attackCell.cell.y < bottom)
            {
                bottom = attackCell.cell.y;
            }
            if (attackCell.cell.y > top)
            {
                top = attackCell.cell.y;
            }
        }

        if (top < bottom)
        {
            return 1;
        }
        return top - bottom + 1;
    }

    // 코루틴에서 무기 동작을 기다린다. 추가타 장면에서는 FollowUpHit으로 앞서 계산한 피해를 보여 준다.
    private IEnumerator WeaponeffectOn(WeaponData weapon)
    {
        WeaponEffect.gameObject.SetActive(true);

        // 단계별 그림이 있으면 그걸 (예: Sword_3 = 청새치), 없으면 무기 종류 그림
        string newWeapon = weapon.name;

        if (!spriteAnimator.HasState(newWeapon))
        {
            newWeapon = weapon.weaponType.ToString();
        }

        spriteAnimator.SetState(newWeapon, true);

        // 무기 소리 (Resources/Sounds/Sword_1, Gun_1 … 중 랜덤, 길면 자름)
        if (weapon.weaponType == WeaponType.Magic)
        {
            GameSound.Play("Magic", 2.5f);
        }
        else
        {
            GameSound.Play(weapon.weaponType.ToString(), 1.5f);
        }

        if (weapon.weaponType == WeaponType.Sword) // 검은 범위 가로에 맞춰 크기 (swordSize 대신 sashimiSize)
        {
            FitToRange(weapon, sashimiSize);
        }

        if (weapon.weaponType == WeaponType.Magic) // 마법도 범위 칸 수에 맞춰 크기 (스테이지마다 칸 크기가 달라서)
        {
            if (newWeapon == "Magic")
            {
                FitToRange(weapon, magicFitSize);
            }
            else
            {
                FitToRange(weapon, magicPlusFitSize); // 강화 그림은 그림 칸에 여백이 있어서 더 키움
            }
        }

        yield return new WaitForSeconds(spriteAnimator.Duration);

        // 총: 복어가 날아간 뒤 범위 위에서 터짐 (WeaponEffectCollection의 GunBurst)
        if (weapon.weaponType == WeaponType.Gun && spriteAnimator.HasState("GunBurst"))
        {
            // 강화한 총(Gun_1, Gun_2)은 더 크게 터지는 그림
            string burst = "GunBurst";

            if (weapon.name != "Gun_0" && spriteAnimator.HasState("GunBurstPlus"))
            {
                burst = "GunBurstPlus";
            }

            spriteAnimator.SetState(burst, true);
            FitToRange(weapon, gunBurstSize * 0.75f); // 새 터짐 그림이 범위보다 커 보여서 줄임 (씬 값은 그대로)
            yield return new WaitForSeconds(spriteAnimator.Duration);
        }

        // 검 추가공격: 같은 자리에서 청새치를 한 번 더 휘두름 (WeaponEffectCollection의 FollowUp)
        if (followUp && spriteAnimator.HasState("FollowUp"))
        {
            spriteAnimator.SetState("FollowUp", true);
            FitToRange(weapon, marlinSize);

            // 휘두르는 중간에 맞음 (데미지 숫자·흔들림·소리)
            float half = spriteAnimator.Duration / 2f;
            yield return new WaitForSeconds(half);
            battle.FollowUpHit();
            yield return new WaitForSeconds(half);
        }
        else if (followUp)
        {
            battle.FollowUpHit(); // 청새치 그림이 없어도 맞는 연출은 함
        }

        WeaponEffect.gameObject.SetActive(false);

        // 최대 강화: 청새치 초밥 먹기
        if (eatSushi)
        {
            yield return StartCoroutine(battle.EatSushiAni());
        }

        followUp = false;
        eatSushi = false;

        battle.FinishAnim(); 
    }

    // ===== 적 공격 이펙트 =====
    // Resources/Animations/EnemyEffectCollection 에 스킬 key 이름으로 이펙트 애니메이션을 넣어 둠
    // 이펙트 그림은 한 칸 = 400px (PPU 525) 으로 그려져 있어서, 맵 칸 크기에 맞게 키움

    [SerializeField] float enemyEffectTileSize = 0.762f; // 이펙트 그림에서 한 칸 크기 (400 / 525)

    GameObject enemyEffect;
    SpriteAnimator enemyEffectAnimator;
    SpriteRenderer enemyEffectRenderer;

    public float EnemyEffectOn(EnemySkillData skill, int direction) // 이펙트 재생하고 걸리는 시간을 돌려줌 (이펙트 없으면 0)
    {
        if (enemyEffect == null)
        {
            MakeEnemyEffect();
        }

        if (enemyEffectAnimator == null)
        {
            return 0f;
        }

        // 이펙트 고르기
        // 1) 스킬 key 그대로 있으면 그 그림을 방향대로 돌려서 씀
        // 2) 없으면 방향별 그림 (key_Back 위, key_Front 아래, key_Side 옆) 을 안 돌리고 씀. 왼쪽은 좌우 뒤집기
        string state = skill.name;
        float angle = DirectionAngle(direction) - EnemyEffectArtAngle(skill.name);
        bool flip = false;

        if (skill.name.StartsWith("Glue")) // 딱풀은 위에서 떨어지는 그림이라 안 돌림
        {
            angle = 0f;
        }

        if (!enemyEffectAnimator.HasState(state))
        {
            state = skill.name + DirectionName(direction);
            angle = 0f;

            if (direction == 3)
            {
                flip = true;
            }
        }

        if (!enemyEffectAnimator.HasState(state))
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

        if (skill.name == "Oni_Slash") // 1스테 그림은 적을 가운데 둔 3x3 그림이라 적 위치가 가운데
        {
            middle = Vector2.zero;
        }

        Vector3 position = enemyPosition;
        position.x += middle.x * map.TileWidthSize;
        position.y += middle.y * map.TileHeightSize;
        position.z = enemyEffect.transform.position.z;
        enemyEffect.transform.position = position;

        // 3. 회전 (방향별 그림이면 0), 왼쪽 옆 그림은 뒤집기
        enemyEffect.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        enemyEffectRenderer.flipX = flip;

        // 4. 크기: 그림 한 칸이 맵 한 칸이 되게
        float size = map.TileWidthSize / enemyEffectTileSize;
        float stretch = 1f;

        if (skill.name.StartsWith("Ruler_Memory_1")) // 자 그림은 5칸 길이 → 공격 칸 수만큼 늘림
        {
            stretch = skill.skillRD.Count / 5f;
        }
        if (skill.name.StartsWith("Ruler_Memory_2")) // 대각선은 한 칸이 1.41배 길어서
        {
            stretch = skill.skillRD.Count * 1.41f / 5f;
        }

        enemyEffect.transform.localScale = new Vector3(size * stretch, size, 1f);

        enemyEffect.SetActive(true);
        enemyEffectAnimator.SetState(state, true);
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

        enemyEffectRenderer = enemyEffect.AddComponent<SpriteRenderer>();
        enemyEffectRenderer.sortingLayerName = "Default";
        enemyEffectRenderer.sortingOrder = 10; // 플레이어(7)·적(6)보다 위

        enemyEffectAnimator = enemyEffect.AddComponent<SpriteAnimator>();
        enemyEffectAnimator.SetCollection(collection);

        enemyEffect.SetActive(false);
    }

    private IEnumerator EnemyEffectOff(float duration)
    {
        yield return new WaitForSeconds(duration);

        enemyEffect.SetActive(false);
    }

    private Vector2 RotateMiddle(Vector2 middle, int direction) // 효과 중심은 반 칸 단위일 수 있어 실수 좌표로 회전 (0 위, 1 아래, 2 오른쪽, 3 왼쪽)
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

    private string DirectionName(int direction) // 방향별 그림 이름 붙이는 말
    {
        if (direction == 1)
        {
            return "_Front";
        }
        if (direction == 2 || direction == 3)
        {
            return "_Side";
        }
        return "_Back";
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
        if (skillKey.StartsWith("Wrath_Slash")) // 4스테 일반 공격: 위에서 아래로 내려치는 그림
        {
            return 180f;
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
