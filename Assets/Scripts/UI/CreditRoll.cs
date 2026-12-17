// 크레딧 올라가는 화면. 끝나면 정해둔 씬으로 돌아감

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 크레딧 씬(Credit)에 있음. 화면은 코드로 만듦
// 글은 Resources/Credits/Credits.txt 에서 읽음 (# 큰 제목, ## 역할, 나머지는 이름, 빈 줄은 띄우기)
// 아래에서 위로 올라감. 누르고 있으면 빨리, 건너뛰기 누르면 바로 다음 씬
// 다른 씬에서 CreditRoll.Play("stg_CLR") → 크레딧 보고 stg_CLR 로
// 타이틀 화면 왼쪽 아래에 '크레딧' 버튼을 코드로 붙임 (타이틀 씬은 안 건드림)
public class CreditRoll : MonoBehaviour
{
    public float speed = 120f;      // 올라가는 속도 (1초에 몇 픽셀)
    public float fastSpeed = 480f;  // 누르고 있을 때 속도

    static string nextScene; // 다 보면 갈 씬 (비어 있으면 타이틀)

    RectTransform roll;      // 올라가는 글 묶음
    RectTransform skipButton;
    float rollHeight;
    bool finished;

    float rollWidth = 470f;  // 글 칸 너비 (갈색 종이 안)

    Color paperColor = new Color(0.97f, 0.95f, 0.88f);
    Color pencilColor = new Color(0.25f, 0.25f, 0.3f);
    Color roleColor = new Color(0.55f, 0.35f, 0.75f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        nextScene = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (SceneManager.GetActiveScene().name == "Title")
        {
            MakeTitleButton();
        }
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Title")
        {
            MakeTitleButton();
        }
    }

    public static void Play(string sceneName)
    {
        nextScene = sceneName;
        SceneManager.LoadScene("Credit");
    }

    public static void SetNext(string sceneName) // 만화 보고 크레딧으로 올 때, 크레딧 다음 씬을 미리 정해 둠
    {
        nextScene = sceneName;
    }


    // 타이틀 '크레딧' 버튼

    static void MakeTitleButton()
    {
        GameObject root = new GameObject("CreditButtonCanvas");

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();

        GameObject buttonObject = new GameObject("CreditButton", typeof(RectTransform));
        buttonObject.transform.SetParent(root.transform, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(30f, 30f);
        rect.sizeDelta = new Vector2(170f, 60f);
        rect.localRotation = Quaternion.Euler(0f, 0f, 3f); // 살짝 삐뚤게 붙인 쪽지

        Image image = buttonObject.AddComponent<Image>();
        Sprite note = Resources.Load<Sprite>("Juice/postit_yellow");

        if (note != null)
        {
            image.sprite = note;
        }
        else
        {
            image.color = new Color(1f, 0.95f, 0.6f);
        }

        Button button = buttonObject.AddComponent<Button>();
        button.onClick.AddListener(GoTitle);

        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(buttonObject.transform, false);
        Stretch(textObject.GetComponent<RectTransform>());

        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = GameFont.Font;
        text.text = "크레딧";
        text.fontSize = 32;
        text.color = new Color(0.25f, 0.25f, 0.3f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }


    // 크레딧 화면

    void Start()
    {
        Time.timeScale = 1f;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // 배경 그림 (오른쪽 갈색 종이 칸에 글이 올라감). 그림 없으면 공책 종이색
        GameObject back = new GameObject("Background", typeof(RectTransform));
        back.transform.SetParent(transform, false);
        Stretch(back.GetComponent<RectTransform>());

        Image backImage = back.AddComponent<Image>();
        Sprite backSprite = Resources.Load<Sprite>("Credits/CreditBackground");

        if (backSprite != null)
        {
            backImage.sprite = backSprite;
        }
        else
        {
            backImage.color = paperColor;
        }

        // 글이 보이는 칸 = 그림 오른쪽 갈색 종이 (1920 중 1405 ~ 1920), 칸 밖으로 나간 글은 안 보이게
        GameObject area = new GameObject("TextArea", typeof(RectTransform));
        area.transform.SetParent(transform, false);

        RectTransform areaRect = area.GetComponent<RectTransform>();
        areaRect.anchorMin = new Vector2(1405f / 1920f, 0f);
        areaRect.anchorMax = new Vector2(1f, 1f);
        areaRect.offsetMin = Vector2.zero;
        areaRect.offsetMax = Vector2.zero;

        area.AddComponent<RectMask2D>();

        // 올라가는 글 묶음
        GameObject rollObject = new GameObject("Roll", typeof(RectTransform));
        rollObject.transform.SetParent(area.transform, false);
        roll = rollObject.GetComponent<RectTransform>();
        roll.anchorMin = new Vector2(0.5f, 0f);
        roll.anchorMax = new Vector2(0.5f, 0f);
        roll.pivot = new Vector2(0.5f, 1f);
        roll.sizeDelta = new Vector2(rollWidth, 0f);

        MakeLines();

        // 화면 아래에서 시작
        roll.anchoredPosition = new Vector2(0f, 0f);

        // 건너뛰기 버튼
        GameObject skip = new GameObject("Skip", typeof(RectTransform));
        skip.transform.SetParent(transform, false);
        skipButton = skip.GetComponent<RectTransform>();
        skipButton.anchorMin = new Vector2(0f, 0f); // 왼쪽 아래 (오른쪽은 글 칸)
        skipButton.anchorMax = new Vector2(0f, 0f);
        skipButton.pivot = new Vector2(0f, 0f);
        skipButton.anchoredPosition = new Vector2(20f, 20f);
        skipButton.sizeDelta = new Vector2(160f, 56f);

        skip.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.85f);

        Button skipClick = skip.AddComponent<Button>();
        skipClick.onClick.AddListener(Finish);

        TMP_Text skipText = MakeText(skip.transform, "건너뛰기 ▶▶", 28, pencilColor);
        Stretch(skipText.rectTransform);
    }

    void MakeLines()
    {
        TextAsset file = Resources.Load<TextAsset>("Credits/Credits");
        string[] lines = { "# 크레딧", "Credits.txt 가 없어요" };

        if (file != null)
        {
            lines = file.text.Split('\n');
        }

        float y = 0f;

        // 맨 위에 게임 아이콘
        Texture2D iconTexture = Resources.Load<Texture2D>("Credits/GameIcon");

        if (iconTexture != null)
        {
            GameObject icon = new GameObject("Icon", typeof(RectTransform));
            icon.transform.SetParent(roll, false);

            RectTransform iconRect = icon.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 1f);
            iconRect.anchorMax = new Vector2(0.5f, 1f);
            iconRect.pivot = new Vector2(0.5f, 1f);
            iconRect.sizeDelta = new Vector2(280f, 280f);
            iconRect.anchoredPosition = new Vector2(0f, y);
            iconRect.localRotation = Quaternion.Euler(0f, 0f, -4f);

            Image iconImage = icon.AddComponent<Image>();
            iconImage.sprite = Sprite.Create(iconTexture, new Rect(0, 0, iconTexture.width, iconTexture.height), new Vector2(0.5f, 0.5f));

            y -= 330f;
        }

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();

            if (line == "")
            {
                y -= 50f;
                continue;
            }

            int size = 34;
            Color color = pencilColor;

            if (line.StartsWith("## "))
            {
                line = line.Substring(3);
                size = 30;
                color = roleColor;
                y -= 20f;
            }
            else if (line.StartsWith("# "))
            {
                line = line.Substring(2);
                size = 60;
            }

            TMP_Text text = MakeText(roll, line, size, color);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(rollWidth, size * 1.4f);
            rect.anchoredPosition = new Vector2(0f, y);

            y -= size * 1.4f;
        }

        rollHeight = -y;
    }

    void Update()
    {
        if (finished)
        {
            return;
        }

        bool fast = false;

        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            fast = true;
        }

        if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed)
        {
            fast = true;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Finish();
            return;
        }

        float moveSpeed = speed;

        if (fast)
        {
            moveSpeed = fastSpeed;
        }

        Vector2 position = roll.anchoredPosition;
        position.y += moveSpeed * Time.unscaledDeltaTime;

        // 마지막 줄이 화면 가운데쯤 오면 멈추고 잠깐 기다렸다 넘어감
        float endY = rollHeight + 540f - 100f;

        if (position.y >= endY)
        {
            position.y = endY;
            roll.anchoredPosition = position;
            finished = true;
            StartCoroutine(EndWait());
            return;
        }

        roll.anchoredPosition = position;
    }

    IEnumerator EndWait()
    {
        yield return new WaitForSecondsRealtime(2.5f);
        Finish();
    }

    void Finish()
    {
        finished = true;

        string sceneName = nextScene;
        nextScene = null;

        if (string.IsNullOrEmpty(sceneName))
        {
            sceneName = "Title";
        }

        SceneManager.LoadScene(sceneName);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    TMP_Text MakeText(Transform parent, string message, int size, Color color)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = GameFont.Font;
        text.text = message;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        return text;
    }

    static void GoTitle() // 건너뛰기 버튼
    {
        Play("Title");
    }
}
