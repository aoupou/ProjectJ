// 마우스 옆에 뜨는 설명 창 (아이템, 오브젝트, 캐릭터 다 이거 씀). 마우스 따라다님

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 아이템 툴팁: 마우스 옆에 이름 + 효과 설명
// 씬에 안 붙여도 됨. HoverTooltip.Show(아이템) / HoverTooltip.Hide() 부르면 처음에 저절로 만들어짐
public class HoverTooltip : MonoBehaviour
{
    static HoverTooltip instance;

    RectTransform box;
    TMP_Text text;
    Canvas canvas;
    Object textOwner;

    // 오브젝트 설명은 포스트잇 모양 (아이템은 원래 종이 상자)
    Image background;
    Outline outline;
    VerticalLayoutGroup layout;
    GameObject tape;
    Sprite noteSprite;
    TMP_FontAsset normalFont;

    public static void Show(ItemData item)
    {
        if (item == null)
        {
            return;
        }

        if (instance == null)
        {
            Make();
        }

        string effect = item.effectText;

        if (effect == null)
        {
            effect = "";
        }

        instance.textOwner = null;
        instance.text.text = "<b>" + item.itemName + "</b>\n<size=80%>" + effect + "</size>";
        instance.PostItLook(false);
        instance.box.gameObject.SetActive(true);
        instance.FollowMouse();
    }

    // 아이템 말고 아무 글이나 (판 위 오브젝트 툴팁)
    public static void ShowObject(string title, string body, Object owner = null)
    {
        if (instance == null)
        {
            Make();
        }

        string content = "<b>" + title + "</b>\n<size=80%>" + body + "</size>";
        if (instance.box.gameObject.activeSelf && instance.tape.activeSelf &&
            instance.textOwner == owner && instance.text.text == content)
            return;

        instance.textOwner = owner;
        instance.text.text = content;
        instance.PostItLook(true);
        instance.box.gameObject.SetActive(true);
        instance.FollowMouse();
    }

    public static void Hide(Object owner = null)
    {
        if (instance != null && (owner == null || instance.textOwner == owner))
        {
            instance.textOwner = null;
            instance.box.gameObject.SetActive(false);
        }
    }

    static void Make()
    {
        GameObject root = new GameObject("HoverTooltip");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<HoverTooltip>();

        // 씬 넘어가면 툴팁 끄기 (띄운 오브젝트가 사라져서 Hide를 못 부르고 남는 버그)
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        // 맨 위에 그리는 캔버스
        instance.canvas = root.AddComponent<Canvas>();
        instance.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        instance.canvas.sortingOrder = 500;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 종이 색 상자 + 검은 테두리
        GameObject boxObject = new GameObject("Box");
        boxObject.transform.SetParent(root.transform, false);

        Image background = boxObject.AddComponent<Image>();
        instance.background = background;
        background.color = new Color(1f, 0.98f, 0.9f, 0.97f);
        background.raycastTarget = false; // 툴팁이 마우스를 가리면 깜빡거림

        Outline outline = boxObject.AddComponent<Outline>();
        instance.outline = outline;
        outline.effectColor = new Color(0.1f, 0.1f, 0.12f);
        outline.effectDistance = new Vector2(3f, -3f);

        VerticalLayoutGroup layout = boxObject.AddComponent<VerticalLayoutGroup>();
        instance.layout = layout;
        layout.padding = new RectOffset(18, 18, 14, 14);
        layout.childControlWidth = true;
        layout.childControlHeight = true;

        ContentSizeFitter fitter = boxObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        instance.box = boxObject.GetComponent<RectTransform>();
        instance.box.sizeDelta = new Vector2(420f, 100f); // 가로 420 고정, 세로는 글자 따라

        // 글자
        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(boxObject.transform, false);

        instance.text = textObject.AddComponent<TextMeshProUGUI>();
        instance.text.fontSize = 30;
        instance.text.color = new Color(0.15f, 0.15f, 0.18f);
        instance.text.raycastTarget = false;
        instance.normalFont = instance.text.font;

        // 포스트잇 위에 붙일 테이프 (글자 배치에는 안 끼게)
        instance.noteSprite = Resources.Load<Sprite>("Juice/postit_yellow");

        instance.tape = new GameObject("Tape", typeof(RectTransform));
        instance.tape.transform.SetParent(boxObject.transform, false);

        LayoutElement ignore = instance.tape.AddComponent<LayoutElement>();
        ignore.ignoreLayout = true;

        RectTransform tapeRect = instance.tape.GetComponent<RectTransform>();
        tapeRect.anchorMin = new Vector2(0.5f, 1f);
        tapeRect.anchorMax = new Vector2(0.5f, 1f);
        tapeRect.sizeDelta = new Vector2(120f, 32f);
        tapeRect.anchoredPosition = new Vector2(0f, -4f);
        tapeRect.localRotation = Quaternion.Euler(0f, 0f, 4f);

        Image tapeImage = instance.tape.AddComponent<Image>();
        tapeImage.sprite = Resources.Load<Sprite>("Juice/tape_red");
        tapeImage.raycastTarget = false;
        instance.tape.SetActive(false);

        boxObject.SetActive(false);
    }

    // true: 포스트잇 (오브젝트 설명), false: 종이 상자 (아이템)
    void PostItLook(bool postIt)
    {
        if (postIt)
        {
            background.sprite = noteSprite;
            background.color = Color.white;
            outline.enabled = false;
            tape.SetActive(true);
            layout.padding = new RectOffset(28, 28, 34, 30);
            box.sizeDelta = new Vector2(340f, box.sizeDelta.y);
            box.localRotation = Quaternion.Euler(0f, 0f, -2f);
            text.font = GameFont.Font;
            text.color = new Color(0.2f, 0.2f, 0.25f); // 연필색

            if (noteSprite == null)
            {
                background.color = new Color(1f, 0.9f, 0.3f);
            }
        }
        else
        {
            background.sprite = null;
            background.color = new Color(1f, 0.98f, 0.9f, 0.97f);
            outline.enabled = true;
            tape.SetActive(false);
            layout.padding = new RectOffset(18, 18, 14, 14);
            box.sizeDelta = new Vector2(420f, box.sizeDelta.y);
            box.localRotation = Quaternion.identity;
            text.font = normalFont;
            text.color = new Color(0.15f, 0.15f, 0.18f);
        }
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Hide();
    }

    void Update()
    {
        if (box.gameObject.activeSelf)
        {
            FollowMouse();
        }
    }

    void FollowMouse()
    {
        if (Mouse.current == null)
        {
            return;
        }

        Vector2 mouse = Mouse.current.position.ReadValue();
        float scale = canvas.scaleFactor;

        // 기본은 마우스 오른쪽 아래, 화면 오른쪽/아래 끝이면 반대쪽으로
        float pivotX = 0f;
        float pivotY = 1f;
        float offsetX = 24f;
        float offsetY = -24f;

        if (mouse.x + (box.rect.width + 40f) * scale > Screen.width)
        {
            pivotX = 1f;
            offsetX = -24f;
        }

        if (mouse.y - (box.rect.height + 40f) * scale < 0f)
        {
            pivotY = 0f;
            offsetY = 24f;
        }

        box.pivot = new Vector2(pivotX, pivotY);
        box.position = new Vector3(mouse.x + offsetX * scale, mouse.y + offsetY * scale, 0f);
    }
}
