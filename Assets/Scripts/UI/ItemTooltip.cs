using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 아이템 툴팁: 마우스 옆에 이름 + 효과 설명
// 씬에 안 붙여도 됨. ItemTooltip.Show(아이템) / ItemTooltip.Hide() 부르면 처음에 저절로 만들어짐
public class ItemTooltip : MonoBehaviour
{
    static ItemTooltip instance;

    RectTransform box;
    TMP_Text text;
    Canvas canvas;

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

        instance.text.text = "<b>" + item.itemName + "</b>\n<size=80%>" + effect + "</size>";
        instance.box.gameObject.SetActive(true);
        instance.FollowMouse();
    }

    // 아이템 말고 아무 글이나 (판 위 오브젝트 툴팁)
    public static void ShowText(string title, string body)
    {
        if (instance == null)
        {
            Make();
        }

        instance.text.text = "<b>" + title + "</b>\n<size=80%>" + body + "</size>";
        instance.box.gameObject.SetActive(true);
        instance.FollowMouse();
    }

    public static void Hide()
    {
        if (instance != null)
        {
            instance.box.gameObject.SetActive(false);
        }
    }

    static void Make()
    {
        GameObject root = new GameObject("ItemTooltip");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<ItemTooltip>();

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
        background.color = new Color(1f, 0.98f, 0.9f, 0.97f);
        background.raycastTarget = false; // 툴팁이 마우스를 가리면 깜빡거림

        Outline outline = boxObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.1f, 0.1f, 0.12f);
        outline.effectDistance = new Vector2(3f, -3f);

        VerticalLayoutGroup layout = boxObject.AddComponent<VerticalLayoutGroup>();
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

        boxObject.SetActive(false);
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
