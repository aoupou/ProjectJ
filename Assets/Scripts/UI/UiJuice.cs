// 씬 로드 이벤트에서 화면별 연출을 준비한다. 다른 UI도 이곳에 강조 효과나 짧은 안내 문구를 요청한다.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 화면 연출 (전투 말고 다른 화면도). 씬에 안 붙여도 게임 시작하면 생김
// 버튼, 창 열기(종이 놓기), 포스트잇 쪽지, 결과 화면
public class UiJuice : MonoBehaviour
{
    static UiJuice instance;

    Canvas canvas;
    GameObject lastNote;  // 지금 붙어 있는 포스트잇

    Sprite noteSprite;
    Sprite tapeSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        StartScene(SceneManager.GetActiveScene().name);
    }

    // 플레이 다시 눌러도 static 값이 안 지워져서(도메인 리로드 꺼짐) 직접 비움
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // 새 씬마다 필요한 화면 효과를 다시 연결한다.
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartScene(scene.name);
    }

    static void StartScene(string sceneName)
    {
        Make();
        instance.StopAllCoroutines();
        AddButtonJuice();

        // 지난 씬 포스트잇 치움
        if (instance.lastNote != null)
        {
            Destroy(instance.lastNote);
        }

        instance.StartCoroutine(instance.SceneJuice(sceneName));
    }

    static void Make()
    {
        if (instance != null)
        {
            return;
        }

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

        instance.noteSprite = Resources.Load<Sprite>("Juice/postit_yellow");
        instance.tapeSprite = Resources.Load<Sprite>("Juice/tape_red");
    }

    // 씬마다 따로

    IEnumerator SceneJuice(string sceneName)
    {
        yield return null; // 씬 스크립트들이 Start에서 글자(골드 등)를 다 채운 다음

        if (sceneName == "stg_CLR" || sceneName == "Game_Over")
        {
            StartCoroutine(ResultDrop());
        }

        if (sceneName == "Title")
        {
            TitleFloat();
        }
    }

    // 클리어·게임오버: 화면 위 것들이 종이처럼 하나씩 놓임 + 숫자는 0부터 올라감
    IEnumerator ResultDrop()
    {
        List<RectTransform> parts = new List<RectTransform>();

        foreach (Canvas sceneCanvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (sceneCanvas == canvas || sceneCanvas.isRootCanvas == false)
            {
                continue;
            }

            foreach (Transform child in sceneCanvas.transform)
            {
                RectTransform rect = child.GetComponent<RectTransform>();

                if (rect == null || child.gameObject.activeInHierarchy == false)
                {
                    continue;
                }

                // 화면 거의 다 덮는 배경은 그대로
                if (rect.rect.width > 1500f && rect.rect.height > 800f)
                {
                    continue;
                }

                parts.Add(rect);

                // 놓기 전엔 안 보이게
                CanvasGroup group = child.GetComponent<CanvasGroup>();

                if (group == null)
                {
                    group = child.gameObject.AddComponent<CanvasGroup>();
                }

                group.alpha = 0f;
            }
        }

        foreach (RectTransform part in parts)
        {
            if (part == null)
            {
                continue;
            }

            part.GetComponent<CanvasGroup>().alpha = 1f;
            Drop(part);

            foreach (TMP_Text text in part.GetComponentsInChildren<TMP_Text>())
            {
                StartCoroutine(CountUp(text));
            }

            yield return new WaitForSecondsRealtime(0.12f);
        }
    }

    // "획득 골드 : 120" 처럼 띄어쓰기 뒤 마지막이 숫자면 0부터 올라감
    IEnumerator CountUp(TMP_Text text)
    {
        string full = text.text;
        int space = full.LastIndexOf(' ');
        string front = full.Substring(0, space + 1);
        string last = full.Substring(space + 1);
        int value;

        if (int.TryParse(last, out value) == false)
        {
            yield break;
        }

        float time = 0f;

        while (time < 0.6f && text != null)
        {
            time += Time.unscaledDeltaTime;

            int now = (int)(value * (time / 0.6f));

            if (now > value)
            {
                now = value;
            }

            text.text = front + now;
            yield return null;
        }

        if (text != null)
        {
            text.text = full;
            Punch(text, 0.2f);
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
                {
                    image.gameObject.AddComponent<Floaty>();
                }
            }
        }
    }


    // 버튼

    static void AddButtonJuice()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Button button in buttons)
        {
            if (button.GetComponent<ButtonJuice>() == null)
            {
                button.gameObject.AddComponent<ButtonJuice>();
            }
        }
    }


    // 다른 스크립트에서 부르는 것

    static PaperJuice GetPaper(Component target)
    {
        PaperJuice paper = target.GetComponent<PaperJuice>();

        if (paper == null)
        {
            paper = target.gameObject.AddComponent<PaperJuice>();
        }

        return paper;
    }

    // 창 열 때: 종이를 책상에 툭 놓는 느낌
    public static void PopIn(Component target)
    {
        Drop(target);
    }

    public static void Drop(Component target)
    {
        if (target == null || target.gameObject.activeInHierarchy == false)
        {
            return;
        }

        GetPaper(target).Drop();
    }

    // 실패: 종이가 팔랑팔랑 (power가 클수록 많이)
    public static void Shake(Component target, float power = 12f)
    {
        if (target == null || target.gameObject.activeInHierarchy == false)
        {
            return;
        }

        GetPaper(target).Wobble(power * 0.4f);
    }

    // 톡 튐
    public static void Punch(Component target, float power = 0.25f)
    {
        if (target == null || target.gameObject.activeInHierarchy == false)
        {
            return;
        }

        GetPaper(target).Punch(power);
    }

    // 그림 번쩍 (강화 성공은 노랗게, 실패는 회색)
    public static void FlashImage(Image image, Color color, float time)
    {
        if (image == null || image.gameObject.activeInHierarchy == false)
        {
            return;
        }

        Make();
        instance.StartCoroutine(instance.FlashAni(image, color, time));
    }

    IEnumerator FlashAni(Image image, Color color, float total)
    {
        float time = 0f;

        while (time < total && image != null)
        {
            time += Time.unscaledDeltaTime;
            image.color = Color.Lerp(color, Color.white, time / total);
            yield return null;
        }

        if (image != null)
        {
            image.color = Color.white;
        }
    }


    // 포스트잇 쪽지 (안 되는 이유)

    // 마우스 위에 포스트잇이 탁 붙었다가 떨어짐 (예: "구슬이 부족해요")
    public static void Toast(string message)
    {
        Make();

        Vector2 mouse = new Vector2(Screen.width / 2f, Screen.height / 2f);

        if (Mouse.current != null)
        {
            mouse = Mouse.current.position.ReadValue();
        }

        // 쪽지는 하나만 (여러 번 눌러도 안 쌓이게)
        if (instance.lastNote != null)
        {
            Destroy(instance.lastNote);
        }

        instance.StartCoroutine(instance.NoteAni(message, mouse));
    }

    IEnumerator NoteAni(string message, Vector2 mouse)
    {
        // 포스트잇
        GameObject note = new GameObject("PostItNote", typeof(RectTransform));
        note.transform.SetParent(transform, false);
        lastNote = note;

        RectTransform rect = note.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(260f, 215f);

        Image paper = note.AddComponent<Image>();
        paper.sprite = noteSprite;
        paper.raycastTarget = false;

        if (noteSprite == null)
        {
            paper.color = new Color(1f, 0.9f, 0.3f);
        }

        // 위에 붙인 테이프
        GameObject tape = new GameObject("Tape", typeof(RectTransform));
        tape.transform.SetParent(note.transform, false);

        RectTransform tapeRect = tape.GetComponent<RectTransform>();
        tapeRect.sizeDelta = new Vector2(120f, 32f);
        tapeRect.anchoredPosition = new Vector2(0f, 100f);
        tapeRect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-8f, 8f));

        Image tapeImage = tape.AddComponent<Image>();
        tapeImage.sprite = tapeSprite;
        tapeImage.raycastTarget = false;

        // 손글씨
        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(note.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(210f, 150f);
        textRect.anchoredPosition = new Vector2(0f, -10f);

        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = GameFont.Font;
        text.text = message;
        text.color = new Color(0.2f, 0.2f, 0.25f); // 연필색
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 22;
        text.fontSizeMax = 40;
        text.raycastTarget = false;

        CanvasGroup group = note.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        // 마우스 위에 붙임. 화면 위로 넘치면 마우스 아래로
        float scale = canvas.scaleFactor;
        Vector2 position = mouse + new Vector2(0f, 150f * scale);

        if (position.y + 110f * scale > Screen.height)
        {
            position = mouse - new Vector2(0f, 150f * scale);
        }

        if (position.x - 130f * scale < 0f)
        {
            position.x = 130f * scale;
        }

        if (position.x + 130f * scale > Screen.width)
        {
            position.x = Screen.width - 130f * scale;
        }

        rect.position = position;

        float angle = Random.Range(-7f, 7f);
        float time = 0f;
        float total = JuiceSettings.toastTime + 0.3f;

        while (time < total)
        {
            // 새 쪽지가 떠서 이 쪽지가 지워졌으면 끝
            if (note == null)
            {
                yield break;
            }

            time += Time.unscaledDeltaTime;

            if (time < 0.12f)
            {
                // 탁 붙음 (크게 → 원래 크기)
                float size = Mathf.Lerp(1.3f, 1f, time / 0.12f);
                rect.localScale = new Vector3(size, size, 1f);
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            else if (time < total - 0.4f)
            {
                rect.localScale = Vector3.one;
            }
            else
            {
                // 떨어짐: 기울면서 아래로 + 흐려짐
                float r = (time - (total - 0.4f)) / 0.4f;

                rect.localRotation = Quaternion.Euler(0f, 0f, angle + r * 25f);
                rect.position = position - new Vector2(0f, r * r * 120f * scale);
                group.alpha = 1f - r;
            }

            yield return null;
        }

        Destroy(note);
    }
}
