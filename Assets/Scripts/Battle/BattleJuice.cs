// Battle이 타격과 착지를 알리면 흔들림과 섬광, 먼지 등을 재생한다. 실제 HP 계산은 Battle이 맡는다.

using System.Collections;
using TMPro;
using UnityEngine;

// 전투 손맛 (Battle.Start에서 붙음)
// 히트스톱, 화면 흔들림, 맞으면 빨갛게, 밀림, 착지 먼지, HP 낮으면 깜빡, 적 쓰러질 때 슬로우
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

    // 맞았을 때 한 번에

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

        // 맞은 자리에 불꽃 튀기 (센 공격이면 더 많이)
        int sparkCount = 8;

        if (big)
        {
            sparkCount = 14;
        }

        Sparks(target, sparkCount);

        // 숨쉬기 없는 쪽(적)은 맞으면 찌그러졌다 돌아옴
        if (target.GetComponent<JuiceBreath>() == null && squashing == false)
        {
            StartCoroutine(SquashAni(target));
        }

        if (attacker != null)
        {
            Vector3 away = target.position - attacker.position;
            away.z = 0f;
            Nudge(target, away.normalized);
        }
    }

    // 맞은 자리 불꽃

    public void Sparks(Transform target, int count)
    {
        if (dotSprite == null)
        {
            dotSprite = MakeDot();
        }

        // 그림 가운데에서 튐
        Vector3 center = target.position;
        SpriteRenderer body = target.GetComponent<SpriteRenderer>();

        if (body != null)
        {
            center = body.bounds.center;
        }

        for (int i = 0; i < count; i++)
        {
            GameObject spark = new GameObject("Spark");
            SpriteRenderer sparkRenderer = spark.AddComponent<SpriteRenderer>();
            sparkRenderer.sprite = dotSprite;
            sparkRenderer.sortingOrder = 12;

            // 흰색, 노란색 번갈아
            if (i % 2 == 0)
            {
                sparkRenderer.color = Color.white;
            }
            else
            {
                sparkRenderer.color = new Color(1f, 0.85f, 0.3f);
            }

            float size = map.TileWidthSize * Random.Range(0.07f, 0.14f);
            spark.transform.localScale = new Vector3(size, size, 1f);
            spark.transform.position = center;

            // 동그랗게 퍼짐
            float angle = 360f / count * i + Random.Range(-15f, 15f);
            Vector3 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            Vector3 speed = direction * map.TileWidthSize * Random.Range(2.5f, 4.5f);

            StartCoroutine(SparkAni(sparkRenderer, speed));
        }
    }

    IEnumerator SparkAni(SpriteRenderer spark, Vector3 speed)
    {
        float time = 0f;
        Vector3 startScale = spark.transform.localScale;

        while (time < 0.3f)
        {
            time += Time.unscaledDeltaTime;
            spark.transform.position += speed * Time.unscaledDeltaTime;
            speed *= 0.85f; // 점점 느려짐

            float rate = 1f - time / 0.3f;
            spark.transform.localScale = startScale * rate; // 점점 작아짐
            yield return null;
        }

        Destroy(spark.gameObject);
    }

    // 맞으면 찌그러졌다 돌아옴

    bool squashing; // 찌그러지는 중 (겹치면 크기가 틀어져서 한 번에 하나만)

    IEnumerator SquashAni(Transform target)
    {
        squashing = true;
        Vector3 startScale = target.localScale;
        float time = 0f;

        while (time < 0.2f)
        {
            time += Time.unscaledDeltaTime;
            float rate = 1f - time / 0.2f; // 1 → 0

            // 옆으로 퍼지고 위아래로 눌림 → 원래대로
            target.localScale = new Vector3(startScale.x * (1f + 0.25f * rate), startScale.y * (1f - 0.2f * rate), startScale.z);
            yield return null;
        }

        target.localScale = startScale;
        squashing = false;
    }

    // 히트스톱

    public void HitStop(float time)
    {
        if (stopping == false)
        {
            StartCoroutine(HitStopAni(time));
        }
    }

    // 타격 순간에만 시간을 잠시 늦추고 연출이 끝나면 복구한다.
    IEnumerator HitStopAni(float time)
    {
        stopping = true;
        Time.timeScale = 0f;

        yield return new WaitForSecondsRealtime(time);

        Time.timeScale = slowScale * JuiceSettings.gameSpeed; // 슬로우모션 중이었으면 그 속도로 (테스트 창 게임 속도 곱함)
        stopping = false;
    }

    // 화면 흔들림

    public void Shake(float strength)
    {
        if (shakeCamera == null)
        {
            shakeCamera = Camera.main;
        }

        if (strength > shakeNow)
        {
            shakeNow = strength;
        }

        shakeLeft = shakeTime;
    }

    void LateUpdate()
    {
        TakeSettings(); // 테스트 창에서 바꾼 숫자 바로 적용

        // 흔들림: 지난 프레임에 더한 만큼 빼고 새로 더함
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

    // 번쩍임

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

    // 밀렸다 돌아오기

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

    // 착지 먼지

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

    // HP 낮음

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

    // 적 쓰러짐

    public IEnumerator DefeatAni(Transform target) // 멈춤 + 하얗게 번쩍 → 종이 조각 터짐 → 빙글빙글 날아감 → CLEAR 도장
    {
        while (squashing) // 맞고 찌그러지는 게 끝나야 원래 크기를 앎
        {
            yield return null;
        }

        SpriteRenderer body = target.GetComponent<SpriteRenderer>();
        Vector3 startScale = target.localScale;
        Vector3 startPosition = target.position;

        // 1. 마지막 한 방: 잠깐 멈추고 하얗게
        Time.timeScale = 0f;
        Shake(bigShakeStrength * 1.5f);

        for (int i = 0; i < 3; i++) // 하얀색 ↔ 빨간색 깜빡
        {
            if (body != null)
            {
                body.color = new Color(1f, 0.3f, 0.3f);
            }
            yield return new WaitForSecondsRealtime(0.06f);

            if (body != null)
            {
                body.color = Color.white;
            }
            yield return new WaitForSecondsRealtime(0.06f);
        }

        // 2. 종이 조각 + 불꽃 펑
        Confetti(target, 26);
        Sparks(target, 18);
        Shake(bigShakeStrength * 2f);
        GameSound.Play("Paper");

        // 3. 슬로우모션으로 빙글빙글 돌면서 위로 날아가며 작아짐
        slowScale = defeatSlowScale;
        Time.timeScale = slowScale * JuiceSettings.gameSpeed;

        float side = 1f;

        if (Random.value < 0.5f)
        {
            side = -1f;
        }

        float time = 0f;

        while (time < defeatTime)
        {
            time += Time.unscaledDeltaTime;
            float rate = time / defeatTime;

            // 위로 포물선 (올라갔다가 살짝 내려옴) + 옆으로
            float up = rate * 2.5f - rate * rate * 1.5f;
            Vector3 move = new Vector3(side * rate * 2f, up, 0f) * map.TileWidthSize;
            target.position = startPosition + move;

            target.rotation = Quaternion.Euler(0f, 0f, -side * rate * 720f); // 두 바퀴
            target.localScale = startScale * (1f - rate * 0.7f);

            if (body != null)
            {
                Color color = body.color;
                color.a = 1f - rate * rate; // 끝에서 빨리 사라짐
                body.color = color;
            }

            yield return null;
        }

        slowScale = 1f;
        Time.timeScale = JuiceSettings.gameSpeed;

        // 4. CLEAR 도장 쾅
        yield return StartCoroutine(StampAni("CLEAR!"));
    }

    // 종이 조각 (네모, 여러 색, 떨어지면서 빙글빙글)

    void Confetti(Transform target, int count)
    {
        if (dotSprite == null)
        {
            dotSprite = MakeDot();
        }

        Sprite square = MakeSquare();

        Vector3 center = target.position;
        SpriteRenderer body = target.GetComponent<SpriteRenderer>();

        if (body != null)
        {
            center = body.bounds.center;
        }

        Color[] colors =
        {
            new Color(1f, 0.85f, 0.35f),  // 노랑 (포스트잇)
            new Color(1f, 0.55f, 0.65f),  // 분홍
            new Color(0.55f, 0.8f, 1f),   // 하늘
            new Color(0.65f, 0.9f, 0.55f), // 연두
            Color.white,
        };

        for (int i = 0; i < count; i++)
        {
            GameObject piece = new GameObject("Confetti");
            SpriteRenderer pieceRenderer = piece.AddComponent<SpriteRenderer>();
            pieceRenderer.sprite = square;
            pieceRenderer.color = colors[i % colors.Length];
            pieceRenderer.sortingOrder = 12;

            float size = map.TileWidthSize * Random.Range(0.1f, 0.2f);
            piece.transform.localScale = new Vector3(size, size * 0.6f, 1f);
            piece.transform.position = center;

            // 위쪽으로 많이 퍼짐
            float angle = Random.Range(20f, 160f);

            if (i % 4 == 0)
            {
                angle = Random.Range(0f, 360f);
            }

            Vector3 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            Vector3 speed = direction * map.TileWidthSize * Random.Range(3f, 6f);

            StartCoroutine(ConfettiAni(pieceRenderer, speed, Random.Range(-720f, 720f)));
        }
    }

    IEnumerator ConfettiAni(SpriteRenderer piece, Vector3 speed, float spin)
    {
        float time = 0f;
        Color color = piece.color;

        while (time < 1.4f)
        {
            time += Time.unscaledDeltaTime;

            speed.y -= map.TileWidthSize * 9f * Time.unscaledDeltaTime; // 중력
            speed *= 0.97f; // 공기 저항
            piece.transform.position += speed * Time.unscaledDeltaTime;
            piece.transform.Rotate(0f, 0f, spin * Time.unscaledDeltaTime);

            if (time > 1f) // 마지막 0.4초 동안 사라짐
            {
                color.a = 1f - (time - 1f) / 0.4f;
                piece.color = color;
            }

            yield return null;
        }

        Destroy(piece.gameObject);
    }

    Sprite MakeSquare() // 흰 네모 그림 (1 x 1 크기)
    {
        Texture2D texture = new Texture2D(4, 4);

        for (int x = 0; x < 4; x++)
        {
            for (int y = 0; y < 4; y++)
            {
                texture.SetPixel(x, y, Color.white);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    // 화면 가운데 도장 쾅

    IEnumerator StampAni(string message)
    {
        GameObject canvasObject = new GameObject("ClearStamp");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 800;

        UnityEngine.UI.CanvasScaler scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject textObject = new GameObject("Stamp", typeof(RectTransform));
        textObject.transform.SetParent(canvasObject.transform, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(1200f, 300f);
        rect.localRotation = Quaternion.Euler(0f, 0f, 8f); // 삐뚤게 찍힌 도장

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = GameFont.Font;
        text.text = message;
        text.fontSize = 200;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.85f, 0.15f, 0.15f);
        text.alignment = TextAlignmentOptions.Center;
        text.outlineWidth = 0.15f;
        text.outlineColor = Color.white;
        text.raycastTarget = false;

        // 크게 → 원래 크기로 쾅
        float time = 0f;

        while (time < 0.15f)
        {
            time += Time.unscaledDeltaTime;
            float rate = time / 0.15f;
            float size = 3f - rate * 2f; // 3배 → 1배
            rect.localScale = new Vector3(size, size, 1f);
            text.alpha = rate;
            yield return null;
        }

        rect.localScale = Vector3.one;
        Shake(bigShakeStrength);
        GameSound.Play("Upgrade");

        // 쾅 한 뒤 살짝 튐
        time = 0f;

        while (time < 0.12f)
        {
            time += Time.unscaledDeltaTime;
            float bounce = 1f + 0.08f * (1f - time / 0.12f);
            rect.localScale = new Vector3(bounce, bounce, 1f);
            yield return null;
        }

        rect.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(0.9f);
    }

    void OnDestroy()
    {
        Time.timeScale = JuiceSettings.gameSpeed; // 씬 바뀔 때 멈춘 채로 남지 않게
    }
}
