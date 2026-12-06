using System.Collections;
using TMPro;
using UnityEngine;

// 전투 손맛 연출 모음 (소리 빼고)
// Battle.Start에서 저절로 붙음 (씬 수정 없음). 숫자는 인스펙터에서 바꿀 수 있음 (플레이 중 Battle 오브젝트에 생김)
//  - 히트스톱: 맞는 순간 잠깐 멈춤
//  - 화면 흔들림
//  - 피격 번쩍임 (빨갛게)
//  - 맞은 쪽 살짝 밀렸다 돌아옴
//  - 착지 먼지
//  - HP 낮으면 HP 꽃잎 빨갛게 깜빡임
//  - 적 쓰러질 때 슬로우모션 + 납작해지며 사라짐
public class BattleJuice : MonoBehaviour
{
    [Header("히트스톱")]
    public float hitStopTime = 0.06f;      // 보통 공격
    public float bigHitStopTime = 0.12f;   // 센 공격 (bigDamage 이상)
    public int bigDamage = 5;

    [Header("화면 흔들림")]
    public float shakeStrength = 0.06f;    // 보통 공격 (월드 단위)
    public float bigShakeStrength = 0.15f; // 센 공격
    public float shakeTime = 0.15f;

    [Header("피격")]
    public Color hitColor = new Color(1f, 0.35f, 0.35f); // 맞으면 잠깐 이 색
    public float flashTime = 0.12f;
    public float nudgeDistance = 0.15f;    // 밀리는 거리 (칸 크기 배율)

    [Header("HP 낮음")]
    [Range(0f, 1f)] public float lowHpRate = 0.3f; // 최대 HP의 이 비율 이하면 깜빡임

    [Header("적 쓰러짐")]
    public float defeatSlowScale = 0.3f;   // 슬로우모션 속도
    public float defeatTime = 0.9f;        // 연출 시간 (실제 초)

    Map map;
    HpFlowers playerFlowers;
    Battle battle;

    bool stopping;      // 히트스톱 중
    float slowScale = 1f; // 슬로우모션 중이면 1보다 작음

    Camera shakeCamera;
    Vector3 shakeOffset; // 지금 카메라에 더해 둔 흔들림
    float shakeLeft;
    float shakeNow;

    Sprite dotSprite; // 먼지용 동그라미 (코드로 만듦)

    public void Setup(Battle owner, Map battleMap, HpFlowers flowers)
    {
        TakeSettings();
        battle = owner;
        map = battleMap;
        playerFlowers = flowers;
    }

    // ===== 맞았을 때 한 번에 =====

    public void Hit(Transform target, Transform attacker, int damage) // 히트스톱 + 흔들림 + 번쩍 + 밀림
    {
        bool big = damage >= bigDamage;

        if (big)
        {
            HitStop(bigHitStopTime);
            Shake(bigShakeStrength);
        }
        else
        {
            HitStop(hitStopTime);
            Shake(shakeStrength);
        }

        Flash(target, hitColor);

        if (attacker != null)
        {
            Vector3 away = target.position - attacker.position;
            away.z = 0f;
            Nudge(target, away.normalized);
        }
    }

    // ===== 히트스톱 =====

    public void HitStop(float time)
    {
        if (!stopping)
        {
            StartCoroutine(HitStopAni(time));
        }
    }

    IEnumerator HitStopAni(float time)
    {
        stopping = true;
        Time.timeScale = 0f;

        yield return new WaitForSecondsRealtime(time);

        Time.timeScale = slowScale * JuiceSettings.gameSpeed; // 슬로우모션 중이었으면 그 속도로 (테스트 창 게임 속도 곱함)
        stopping = false;
    }

    // ===== 화면 흔들림 =====

    public void Shake(float strength)
    {
        if (shakeCamera == null)
        {
            shakeCamera = Camera.main;
        }

        shakeNow = Mathf.Max(shakeNow, strength);
        shakeLeft = shakeTime;
    }

    void LateUpdate()
    {
        TakeSettings(); // 테스트 창에서 바꾼 숫자 바로 적용

        // 흔들림: 지난 프레임에 더한 만큼 빼고, 새로 더함 (카메라를 다른 데서 옮겨도 안 꼬이게)
        if (shakeCamera != null)
        {
            shakeCamera.transform.position -= shakeOffset;
            shakeOffset = Vector3.zero;

            if (shakeLeft > 0f)
            {
                shakeLeft -= Time.unscaledDeltaTime;
                float power = shakeNow * (shakeLeft / shakeTime); // 점점 약해짐
                shakeOffset = new Vector3(Random.Range(-power, power), Random.Range(-power, power), 0f);
                shakeCamera.transform.position += shakeOffset;
            }
            else
            {
                shakeNow = 0f;
            }
        }

        LowHpBlink();
    }

    void TakeSettings() // JuiceSettings(테스트 창 '연출' 탭) 숫자 가져오기
    {
        hitStopTime = JuiceSettings.hitStopTime;
        bigHitStopTime = JuiceSettings.bigHitStopTime;
        bigDamage = JuiceSettings.bigDamage;
        shakeStrength = JuiceSettings.shakeStrength;
        bigShakeStrength = JuiceSettings.bigShakeStrength;
        shakeTime = JuiceSettings.shakeTime;
        flashTime = JuiceSettings.flashTime;
        nudgeDistance = JuiceSettings.nudgeDistance;
        lowHpRate = JuiceSettings.lowHpRate;
        defeatSlowScale = JuiceSettings.defeatSlowScale;
        defeatTime = JuiceSettings.defeatTime;
    }

    // ===== 번쩍임 =====

    public void Flash(Transform target, Color color)
    {
        SpriteRenderer body = target.GetComponent<SpriteRenderer>();

        if (body != null)
        {
            StartCoroutine(FlashAni(body, color));
        }
    }

    IEnumerator FlashAni(SpriteRenderer body, Color color)
    {
        body.color = color;
        yield return new WaitForSecondsRealtime(flashTime);
        body.color = Color.white;
    }

    // ===== 밀렸다 돌아오기 =====

    public void Nudge(Transform target, Vector3 direction)
    {
        StartCoroutine(NudgeAni(target, direction * map.TileWidthSize * nudgeDistance));
    }

    IEnumerator NudgeAni(Transform target, Vector3 offset)
    {
        float time = 0f;
        Vector3 added = Vector3.zero;

        while (time < 0.18f)
        {
            time += Time.unscaledDeltaTime;

            // 0 → 1 → 0 (처음에 확 밀리고 천천히 돌아옴)
            float amount = 1f - time / 0.18f;
            Vector3 now = offset * amount;

            target.position += now - added;
            added = now;
            yield return null;
        }

        target.position -= added;
    }

    // ===== 착지 먼지 =====

    public void Dust(Vector3 feet)
    {
        if (dotSprite == null)
        {
            dotSprite = MakeDot();
        }

        for (int i = 0; i < 6; i++)
        {
            GameObject dot = new GameObject("Dust");
            SpriteRenderer dotRenderer = dot.AddComponent<SpriteRenderer>();
            dotRenderer.sprite = dotSprite;
            dotRenderer.color = new Color(0.55f, 0.5f, 0.45f, 0.8f); // 연필 가루 색
            dotRenderer.sortingOrder = 8;

            float size = map.TileWidthSize * Random.Range(0.06f, 0.12f);
            dot.transform.localScale = new Vector3(size, size, 1f);
            dot.transform.position = feet;

            // 양옆으로 퍼지면서 살짝 위로
            float side = -1f;

            if (i % 2 == 0)
            {
                side = 1f;
            }

            Vector3 speed = new Vector3(side * Random.Range(0.5f, 1.2f), Random.Range(0.2f, 0.6f), 0f) * map.TileWidthSize;
            StartCoroutine(DustAni(dotRenderer, speed));
        }
    }

    IEnumerator DustAni(SpriteRenderer dot, Vector3 speed)
    {
        float time = 0f;
        Color color = dot.color;

        while (time < 0.4f)
        {
            time += Time.deltaTime;
            dot.transform.position += speed * Time.deltaTime;
            speed *= 0.9f; // 점점 느려짐

            color.a = 0.8f * (1f - time / 0.4f);
            dot.color = color;
            yield return null;
        }

        Destroy(dot.gameObject);
    }

    Sprite MakeDot() // 흰 동그라미 그림 (16x16)
    {
        Texture2D texture = new Texture2D(16, 16);

        for (int x = 0; x < 16; x++)
        {
            for (int y = 0; y < 16; y++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f));
                Color pixel = Color.white;

                if (distance > 7.5f)
                {
                    pixel = Color.clear;
                }

                texture.SetPixel(x, y, pixel);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f); // 1 x 1 크기
    }

    // ===== HP 낮음 =====

    void LowHpBlink()
    {
        if (playerFlowers == null || battle == null || battle.PlayerStats == null)
        {
            return;
        }

        int hp = battle.PlayerStats.CurrentHp;
        int maxHp = battle.PlayerStats.MaxHp;

        if (hp > 0 && hp <= maxHp * lowHpRate)
        {
            float blink = (Mathf.Sin(Time.unscaledTime * 8f) + 1f) / 2f; // 0~1 반복
            playerFlowers.SetBlink(blink);
        }
        else
        {
            playerFlowers.SetBlink(0f);
        }
    }

    // ===== 적 쓰러짐 =====

    public IEnumerator DefeatAni(Transform target) // 슬로우모션 + 납작해지면서 투명하게
    {
        slowScale = defeatSlowScale;
        Time.timeScale = slowScale * JuiceSettings.gameSpeed;

        Shake(bigShakeStrength);

        SpriteRenderer body = target.GetComponent<SpriteRenderer>();
        JuiceBreath breath = target.GetComponent<JuiceBreath>();

        if (breath != null)
        {
            breath.enabled = false; // 숨쉬기가 크기를 덮어쓰지 않게
        }

        Vector3 startScale = target.localScale;
        float time = 0f;

        while (time < defeatTime)
        {
            time += Time.unscaledDeltaTime;
            float rate = time / defeatTime;

            // 옆으로 퍼지고 위아래로 납작
            target.localScale = new Vector3(startScale.x * (1f + rate * 0.4f), startScale.y * (1f - rate * 0.8f), startScale.z);

            if (body != null)
            {
                Color color = body.color;
                color.a = 1f - rate;
                body.color = color;
            }

            yield return null;
        }

        slowScale = 1f;
        Time.timeScale = JuiceSettings.gameSpeed;
    }

    void OnDestroy()
    {
        Time.timeScale = JuiceSettings.gameSpeed; // 씬 바뀔 때 멈춘 채로 남지 않게
    }
}
