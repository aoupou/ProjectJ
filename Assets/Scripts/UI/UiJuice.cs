using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 게임 전체 손맛 연출 (전투 말고 다른 화면도). 씬에 안 붙여도 저절로 생김
//  - 씬 바뀔 때 종이색 화면이 걷히면서 들어옴 (페이드 인)
//  - 모든 버튼: 마우스 올리면 살짝 커지고, 누르면 꾹 눌리고, 떼면 톡 튐
//  - 다른 스크립트에서 UiJuice.Punch(글자나 그림) / UiJuice.Shake(창) / UiJuice.PopIn(창) / UiJuice.Toast("안 되는 이유") 불러서 씀
public class UiJuice : MonoBehaviour
{
    static UiJuice instance;

    Canvas canvas;
    Image fade;
    Dictionary<Transform, Vector3> baseScales = new Dictionary<Transform, Vector3>(); // 원래 크기 (연출이 겹쳐도 원래 크기로 돌아오게)
    Dictionary<Transform, Vector3> basePositions = new Dictionary<Transform, Vector3>();

    Vector3 BaseScale(Transform target)
    {
        if (!baseScales.ContainsKey(target))
            baseScales[target] = target.localScale;

        return baseScales[target];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        Make();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AddButtonJuice();
        instance.StartCoroutine(instance.FadeIn());
        instance.StartCoroutine(instance.SceneJuice(SceneManager.GetActiveScene().name));
    }

    // 이 프로젝트는 플레이 다시 눌러도 static 값이 안 지워짐(도메인 리로드 꺼짐) → 시작할 때 직접 비움
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Make(); // 지난 플레이에서 지워진 거면 새로 만듦
        AddButtonJuice();
        instance.StopAllCoroutines();
        instance.baseScales.Clear(); // 씬 바뀌면 옛 오브젝트 지움
        instance.basePositions.Clear();
        instance.StartCoroutine(instance.FadeIn());
        instance.StartCoroutine(instance.SceneJuice(scene.name));
    }

    static void Make()
    {
        if (instance != null)
            return;

        GameObject root = new GameObject("UiJuice");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<UiJuice>();

        instance.canvas = root.AddComponent<Canvas>();
        instance.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        instance.canvas.sortingOrder = 900; // 툴팁(500)보다 위

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 화면 전체 덮는 종이색 판 (페이드용)
        GameObject fadeObject = new GameObject("Fade", typeof(RectTransform));
        fadeObject.transform.SetParent(root.transform, false);
        RectTransform rect = fadeObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        instance.fade = fadeObject.AddComponent<Image>();
        instance.fade.color = new Color(0.98f, 0.96f, 0.9f, 0f);
        instance.fade.raycastTarget = false; // 클릭 안 막음
    }

    // ===== 페이드 인 =====

    IEnumerator FadeIn()
    {
        float time = 0f;

        while (time < JuiceSettings.fadeTime)
        {
            time += Time.unscaledDeltaTime;
            Color color = fade.color;
            color.a = 1f - time / JuiceSettings.fadeTime;
            fade.color = color;
            yield return null;
        }

        Color done = fade.color;
        done.a = 0f;
        fade.color = done;
    }

    // ===== 씬마다 따로 =====

    IEnumerator SceneJuice(string sceneName)
    {
        yield return null; // 씬 스크립트들이 Start에서 글자(골드 등)를 다 채운 다음

        if (sceneName == "stg_CLR" || sceneName == "Game_Over")
        {
            yield return StartCoroutine(ResultPopIn());
        }
        else if (sceneName == "Title")
        {
            TitleFloat();
        }
    }

    // 클리어·게임오버: 화면 위 것들이 위에서부터 하나씩 톡톡 등장 + 숫자는 0부터 올라감
    IEnumerator ResultPopIn()
    {
        List<RectTransform> parts = new List<RectTransform>();

        foreach (Canvas sceneCanvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (sceneCanvas == canvas || !sceneCanvas.isRootCanvas)
                continue;

            foreach (Transform child in sceneCanvas.transform)
            {
                RectTransform rect = child as RectTransform;

                if (rect == null || !child.gameObject.activeInHierarchy)
                    continue;

                // 화면 거의 다 덮는 배경은 그대로
                Vector3[] corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                float area = Mathf.Abs((corners[2].x - corners[0].x) * (corners[2].y - corners[0].y));

                if (area > Screen.width * Screen.height * 0.5f)
                    continue;

                parts.Add(rect);
            }
        }

        // 화면 위쪽부터
        parts.Sort((a, b) => b.position.y.CompareTo(a.position.y));

        foreach (RectTransform part in parts)
        {
            BaseScale(part);
            part.localScale = Vector3.zero;
        }

        foreach (RectTransform part in parts)
        {
            if (part == null)
                continue;

            StartCoroutine(PopInAni(part));

            foreach (TMP_Text text in part.GetComponentsInChildren<TMP_Text>())
            {
                StartCoroutine(CountUp(text));
            }

            yield return new WaitForSecondsRealtime(0.09f);
        }
    }

    // "획득 골드 : 120" 처럼 숫자로 끝나는 글자는 0부터 촤라락
    IEnumerator CountUp(TMP_Text text)
    {
        string full = text.text;
        int digitStart = full.Length;

        while (digitStart > 0 && char.IsDigit(full[digitStart - 1]))
            digitStart--;

        if (digitStart == full.Length) // 숫자로 안 끝남
            yield break;

        string front = full.Substring(0, digitStart);
        int value = int.Parse(full.Substring(digitStart));
        float time = 0f;

        while (time < 0.6f && text != null)
        {
            time += Time.unscaledDeltaTime;
            text.text = front + Mathf.RoundToInt(value * Mathf.Min(1f, time / 0.6f));
            yield return null;
        }

        if (text != null)
        {
            text.text = full;
            StartCoroutine(PunchAni(text.transform, 0.2f));
        }
    }

    // 타이틀: 종이들이 천천히 둥실둥실
    void TitleFloat()
    {
        foreach (Image image in FindObjectsByType<Image>(FindObjectsSortMode.None))
        {
            string name = image.gameObject.name;

            if (name == "Paper" || name.StartsWith("start_") || name == "setting" || name == "quit")
            {
                if (image.GetComponent<Floaty>() == null)
                    image.gameObject.AddComponent<Floaty>();
            }
        }
    }

    // 그림 번쩍 (강화 성공은 노랗게, 실패는 회색)
    public static void FlashImage(Image image, Color color, float time)
    {
        if (image == null || !image.gameObject.activeInHierarchy)
            return;

        Make();
        instance.StartCoroutine(instance.FlashAni(image, color, time));
    }

    IEnumerator FlashAni(Image image, Color color, float time)
    {
        Color original = Color.white;
        float now = 0f;

        while (now < time && image != null)
        {
            now += Time.unscaledDeltaTime;
            image.color = Color.Lerp(color, original, now / time);
            yield return null;
        }

        if (image != null)
            image.color = original;
    }

    // ===== 버튼 =====

    static void AddButtonJuice()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Button button in buttons)
        {
            if (button.GetComponent<ButtonJuice>() == null)
                button.gameObject.AddComponent<ButtonJuice>();
        }
    }

    // ===== 다른 스크립트에서 부르는 것 =====

    // 톡 튐 (1.25배 → 1배)
    public static void Punch(Component target, float power = 0.25f)
    {
        if (target == null || !target.gameObject.activeInHierarchy)
            return;

        Make();
        instance.StartCoroutine(instance.PunchAni(target.transform, power));
    }

    IEnumerator PunchAni(Transform target, float power)
    {
        Vector3 baseScale = BaseScale(target);
        float time = 0f;

        while (time < 0.2f && target != null)
        {
            time += Time.unscaledDeltaTime;
            float size = 1f + power * (1f - time / 0.2f);
            target.localScale = baseScale * size;
            yield return null;
        }

        if (target != null)
            target.localScale = baseScale;
    }

    // 좌우로 덜덜 (실패, 돈 부족)
    public static void Shake(Component target, float power = 12f) // power: 흔들리는 폭 (UI 단위)
    {
        if (target == null || !target.gameObject.activeInHierarchy)
            return;

        Make();
        instance.StartCoroutine(instance.ShakeAni(target.transform, power));
    }

    IEnumerator ShakeAni(Transform target, float strength)
    {
        if (!basePositions.ContainsKey(target))
            basePositions[target] = target.localPosition;

        Vector3 start = basePositions[target];
        float time = 0f;

        while (time < 0.3f && target != null)
        {
            time += Time.unscaledDeltaTime;
            float power = strength * (1f - time / 0.3f);
            target.localPosition = start + new Vector3(Mathf.Sin(time * 70f) * power, 0f, 0f);
            yield return null;
        }

        if (target != null)
            target.localPosition = start;
    }

    // 창이 열릴 때 작게 시작해서 살짝 크게 갔다가 제자리 (0.85 → 1.05 → 1)
    public static void PopIn(Component target)
    {
        if (target == null || !target.gameObject.activeInHierarchy)
            return;

        Make();
        instance.StartCoroutine(instance.PopInAni(target.transform));
    }

    IEnumerator PopInAni(Transform target)
    {
        Vector3 baseScale = BaseScale(target);
        float time = 0f;

        while (time < JuiceSettings.popInTime && target != null)
        {
            time += Time.unscaledDeltaTime;
            float rate = time / JuiceSettings.popInTime;
            float size;

            if (rate < 0.6f)
                size = Mathf.Lerp(0.85f, 1.05f, rate / 0.6f);
            else
                size = Mathf.Lerp(1.05f, 1f, (rate - 0.6f) / 0.4f);

            target.localScale = baseScale * size;
            yield return null;
        }

        if (target != null)
            target.localScale = baseScale;
    }

    // ===== 안 되는 이유 알림 =====

    // 마우스 옆에 빨간 글자가 덜덜 떨다가 위로 올라가며 사라짐 (예: "구슬이 부족해요")
    public static void Toast(string message)
    {
        Make();

        Vector2 position = new Vector2(Screen.width / 2f, Screen.height / 2f);

        if (Mouse.current != null)
            position = Mouse.current.position.ReadValue();

        instance.StartCoroutine(instance.ToastAni(message, position));
    }

    IEnumerator ToastAni(string message, Vector2 position)
    {
        GameObject box = new GameObject("Toast", typeof(RectTransform));
        box.transform.SetParent(transform, false);

        // 종이색 띠 + 글자
        Image background = box.AddComponent<Image>();
        background.color = new Color(1f, 0.97f, 0.9f, 0.95f);
        background.raycastTarget = false;

        Outline outline = box.AddComponent<Outline>();
        outline.effectColor = new Color(0.75f, 0.15f, 0.15f);
        outline.effectDistance = new Vector2(2f, -2f);

        HorizontalLayoutGroup layout = box.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 8, 8);
        layout.childControlWidth = true;
        layout.childControlHeight = true;

        ContentSizeFitter fitter = box.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(box.transform, false);
        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = message;
        text.fontSize = 32;
        text.color = new Color(0.75f, 0.15f, 0.15f);
        text.raycastTarget = false;

        RectTransform rect = box.GetComponent<RectTransform>();
        rect.pivot = new Vector2(0.5f, 0f);
        Vector2 start = position + new Vector2(0f, 30f * canvas.scaleFactor); // 마우스 바로 위

        CanvasGroup group = box.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        float time = 0f;

        float total = JuiceSettings.toastTime;

        while (time < total)
        {
            time += Time.unscaledDeltaTime;

            // 처음 0.25초 덜덜, 0.8초부터 위로 올라가며 사라짐
            float shake = 0f;

            if (time < 0.25f)
                shake = Mathf.Sin(time * 80f) * 8f * (1f - time / 0.25f);

            float rise = 0f;

            if (time > total - 0.4f)
            {
                rise = (time - (total - 0.4f)) * 80f;
                group.alpha = 1f - (time - (total - 0.4f)) / 0.4f;
            }

            rect.position = start + new Vector2(shake, rise) * canvas.scaleFactor;
            yield return null;
        }

        Destroy(box);
    }
}
