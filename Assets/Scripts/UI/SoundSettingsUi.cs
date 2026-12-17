// 설정창 소리 크기 슬라이더 (효과음, 배경음). 바꾸면 바로 적용되고 저장됨

using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 설정창에 효과음 / 배경음 크기 조절 칸을 코드로 붙임 (씬은 안 건드림)
// 설정창 찾는 법: 자식에 quit_setting(닫기)이 있고, quit 나 go_title 버튼도 있는 오브젝트
//   (타이틀 setting (1), 전투 setting (1), 스테이지 선택 setting)
// 값은 PlayerPrefs에 저장 → 다음에 켜도 그대로
public class SoundSettingsUi : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        SfxPlayer.sfxVolume = PlayerPrefs.GetFloat("SfxVolume", 1f);

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        AddToWindows(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AddToWindows(scene);
    }

    static void AddToWindows(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            // 꺼져 있는 것까지 다 찾음 (설정창은 평소에 꺼져 있음)
            foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
            {
                if (IsSettingsWindow(rect))
                {
                    MakePanel(rect);
                }
            }
        }
    }

    static bool IsSettingsWindow(RectTransform window)
    {
        bool hasClose = false;
        bool hasMenu = false;

        foreach (Transform child in window)
        {
            if (child.name == "quit_setting")
            {
                hasClose = true;
            }
            else if (child.name.StartsWith("quit") || child.name == "go_title")
            {
                hasMenu = true;
            }
            else if (child.name == "SoundSettings") // 이미 붙였음
            {
                return false;
            }
        }

        return hasClose && hasMenu;
    }


    // 소리 칸 만들기

    static void MakePanel(RectTransform window)
    {
        // 창 안에서 제일 아래 버튼의 아래쪽 (창 기준 좌표)
        float lowest = 0f;

        foreach (Transform child in window)
        {
            RectTransform childRect = child as RectTransform;

            if (childRect == null || child.name == "quit_setting")
            {
                continue;
            }

            Vector3[] corners = new Vector3[4];
            childRect.GetWorldCorners(corners);
            float bottom = window.InverseTransformPoint(corners[0]).y;

            if (bottom < lowest)
            {
                lowest = bottom;
            }
        }

        GameObject panel = new GameObject("SoundSettings", typeof(RectTransform));
        panel.transform.SetParent(window, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 1f); // 위쪽 기준
        panelRect.sizeDelta = new Vector2(620f, 110f);
        panelRect.anchoredPosition = new Vector2(0f, lowest - 1f);

        // 창이 가로세로 다르게 늘어나 있어서, 거꾸로 줄여서 글자·슬라이더가 안 찌그러지게
        Vector3 windowScale = window.localScale;
        panelRect.localScale = new Vector3(1f / windowScale.x, 1f / windowScale.y, 1f);

        MakeRow(panelRect, "효과음", 0f, SfxPlayer.sfxVolume, ChangeSfx);
        MakeRow(panelRect, "배경음", -55f, BgmPlayer.bgmVolume, ChangeBgm);

        // 모든 설정창에 새 게임 버튼
        panelRect.sizeDelta = new Vector2(620f, 175f);
        MakeNewGameButton(panelRect, -115f);
    }


    // 새 게임 버튼 (실수로 지우지 않게 두 번 눌러야 지워짐)

    static void MakeNewGameButton(RectTransform panel, float y)
    {
        Color pencil = new Color(0.25f, 0.25f, 0.3f);

        Image back = MakeImage(panel, "NewGame", new Color(0.85f, 0.8f, 0.72f));
        back.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        back.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        back.rectTransform.pivot = new Vector2(0.5f, 1f);
        back.rectTransform.sizeDelta = new Vector2(420f, 55f);
        back.rectTransform.anchoredPosition = new Vector2(0f, y);

        TMP_Text text = MakeText(back.transform, "새 게임", 32, pencil);
        Stretch(text.rectTransform);

        Button button = back.gameObject.AddComponent<Button>();
        button.targetGraphic = back;

        bool asked = false;

        button.onClick.AddListener(() =>
        {
            if (!asked)
            {
                asked = true;
                text.text = "진행이 다 지워져요. 한 번 더 누르기";
                text.fontSize = 26;
                return;
            }

            GameSession.ResetForTest(); // 구슬, 강화, 클리어, 인벤 전부 처음으로
            ComicPlayer.ResetSeen();    // 만화도 처음부터 다시 나옴

            asked = false;
            text.text = "처음부터 시작해요";
            text.fontSize = 32;

            // 전투·상점 같은 데서 눌렀으면 타이틀로 (지금 화면에 옛날 진행이 남아 있어서)
            if (SceneManager.GetActiveScene().name != "Title")
            {
                Time.timeScale = JuiceSettings.gameSpeed;
                SceneManager.LoadScene("Title");
            }
        });
    }

    static void ChangeSfx(float value)
    {
        SfxPlayer.sfxVolume = value;
        PlayerPrefs.SetFloat("SfxVolume", value);
        PlayerPrefs.Save();
    }

    static void ChangeBgm(float value)
    {
        BgmPlayer.bgmVolume = value;
        PlayerPrefs.SetFloat("BgmVolume", value);
        PlayerPrefs.Save();
    }

    static void MakeRow(RectTransform panel, string label, float y, float value, UnityEngine.Events.UnityAction<float> onChange)
    {
        Color pencil = new Color(0.25f, 0.25f, 0.3f);

        // 한 줄
        GameObject row = new GameObject(label, typeof(RectTransform));
        row.transform.SetParent(panel, false);

        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 1f);
        rowRect.anchorMax = new Vector2(0.5f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.sizeDelta = new Vector2(620f, 50f);
        rowRect.anchoredPosition = new Vector2(0f, y);

        // 이름 (왼쪽)
        TMP_Text name = MakeText(row.transform, label, 34, pencil);
        Place(name.rectTransform, -230f, 140f, 50f);

        // 퍼센트 (오른쪽)
        TMP_Text percent = MakeText(row.transform, Percent(value), 30, pencil);
        Place(percent.rectTransform, 245f, 110f, 50f);

        // 슬라이더 (가운데)
        GameObject sliderObject = new GameObject("Slider", typeof(RectTransform));
        sliderObject.transform.SetParent(row.transform, false);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        Place(sliderRect, 15f, 320f, 30f);

        // 바탕 줄
        Image back = MakeImage(sliderObject.transform, "Back", new Color(0.8f, 0.78f, 0.72f));
        Stretch(back.rectTransform);
        back.rectTransform.offsetMin = new Vector2(0f, 9f);
        back.rectTransform.offsetMax = new Vector2(0f, -9f);

        // 채워지는 줄
        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        Stretch(fillAreaRect);
        fillAreaRect.offsetMin = new Vector2(0f, 9f);
        fillAreaRect.offsetMax = new Vector2(0f, -9f);

        Image fill = MakeImage(fillArea.transform, "Fill", new Color(0.55f, 0.35f, 0.75f));
        fill.rectTransform.sizeDelta = Vector2.zero;

        // 잡는 동그라미
        GameObject handleArea = new GameObject("Handle Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
        Stretch(handleAreaRect);
        handleAreaRect.offsetMin = new Vector2(12f, 0f);
        handleAreaRect.offsetMax = new Vector2(-12f, 0f);

        Image handle = MakeImage(handleArea.transform, "Handle", pencil);
        handle.rectTransform.sizeDelta = new Vector2(24f, 0f);

        Slider slider = sliderObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = value;

        slider.onValueChanged.AddListener(onChange);

        // 퍼센트 글자도 같이 바꿈
        SliderPercent percentText = slider.gameObject.AddComponent<SliderPercent>();
        percentText.text = percent;
        slider.onValueChanged.AddListener(percentText.Show);
    }

    static string Percent(float value)
    {
        return Mathf.RoundToInt(value * 100f) + "%";
    }

    static void Place(RectTransform rect, float x, float width, float height) // 줄 가운데 기준 x 위치에 놓기
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, 0f);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static Image MakeImage(Transform parent, string name, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    static TMP_Text MakeText(Transform parent, string message, int size, Color color)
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
}

// 슬라이더 옆 퍼센트 글자
public class SliderPercent : MonoBehaviour
{
    public TMP_Text text;

    public void Show(float value)
    {
        text.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}
