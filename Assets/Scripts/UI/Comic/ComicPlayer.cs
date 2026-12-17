// 타이틀과 스테이지에서 요청한 만화를 보여 준다. 관람 기록을 확인한 뒤 지정된 씬으로 이동한다.

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 만화 씬(Comic)에 있음. 컷이 화면에 꽉 차게 확대되고, 클릭하면 다음 컷으로 부드럽게 넘어감
// 다른 씬에서 ComicPlayer.Play("Stg1_Start", "SampleScene") → 만화 씬으로 와서 보여주고 SampleScene으로
// 한 번 본 만화는 다시 안 나오고 바로 다음 씬으로 감 (본 기록은 PlayerPrefs)
// 만화 씬을 바로 열어서 플레이하면 testComic을 보여줌 (플레이 중에 바꾸면 처음부터 다시, 끝나면 다시 처음부터)
public class ComicPlayer : MonoBehaviour
{
    public ComicData[] comics;   // 만화 전부 (이름으로 찾음)
    public ComicData testComic;  // 만화 씬 바로 열었을 때 볼 만화
    public float moveTime = 0.6f;       // 컷에서 컷으로 움직이는 시간
    public bool showWholePage = true;   // 마지막 컷 다음에 페이지 전체 보여주기

    static string pendingComic; // 다른 씬에서 보여달라고 한 만화 이름
    static string pendingScene; // 만화 다 보면 갈 씬

    ComicData comic;
    string nextScene; // 비어 있으면 테스트 중

    RectTransform pageRoot; // 페이지 그림
    RectTransform skipButton;
    bool skipPressed;
    GameObject clickHint;

    int pageIndex;
    int cutIndex;
    bool cutMoving; // 움직이는 중

    float pageWidth;
    float pageHeight;
    Vector2 viewCenter;  // 지금 화면 가운데가 그림 어디인지 (그림 픽셀, 왼쪽 위 0,0)
    float viewWidth;     // 지금 화면에 보이는 그림 폭
    Vector2 targetCenter;
    float targetWidth;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        pendingComic = null;
        pendingScene = null;
    }

    // 이미 본 만화면 바로 이동한다. 처음이면 만화 이름과 목적지를 기억해 Comic 씬에서 이어받는다.
    public static void Play(string comicName, string sceneName)
    {
        // 이미 봤으면 바로 다음 씬
        if (HasSeen(comicName))
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        pendingComic = comicName;
        pendingScene = sceneName;
        SceneManager.LoadScene("Comic");
    }

    public static bool HasSeen(string comicName)
    {
        if (PlayerPrefs.GetInt("Comic_" + comicName, 0) == 1)
        {
            return true;
        }

        return false;
    }

    // 테스트 창용: 본 기록 다 지움
    public static void ResetSeen()
    {
        string[] names = { "Start", "Stg1_Start", "Stg1_End", "Stg2_Start", "Stg2_End", "Stg3_Start", "Stg3_End", "Stg4_Start", "Stg4_End" };

        foreach (string name in names)
        {
            PlayerPrefs.DeleteKey("Comic_" + name);
        }

        PlayerPrefs.Save();
    }

    void Start()
    {
        Make();

        if (pendingComic != null)
        {
            // 다른 씬에서 왔음: 이름으로 만화 찾기
            foreach (ComicData data in comics)
            {
                if (data != null && data.name == pendingComic)
                {
                    comic = data;
                }
            }

            nextScene = pendingScene;

            // 재생을 시작할 때 관람 기록을 남긴다. 전투 저장 파일과 별개이며 만화가 누락된 경우에도 기록된다.
            PlayerPrefs.SetInt("Comic_" + pendingComic, 1);
            PlayerPrefs.Save();

            pendingComic = null;
            pendingScene = null;

            // 그 이름 만화가 없으면 그냥 넘어감
            if (comic == null || comic.pages.Count == 0)
            {
                SceneManager.LoadScene(nextScene);
                return;
            }
        }
        else
        {
            // 만화 씬 바로 열어서 테스트
            comic = testComic;
        }

        if (comic != null && comic.pages.Count > 0)
        {
            ShowPage(0);
        }
    }


    // 화면 만들기

    void Make()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 950; // 다른 UI 전부 위

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // 뒤 화면 가리개 (클릭도 막음)
        GameObject back = new GameObject("Back", typeof(RectTransform));
        back.transform.SetParent(transform, false);
        Stretch(back.GetComponent<RectTransform>());

        Image backImage = back.AddComponent<Image>();
        backImage.color = new Color(0.12f, 0.12f, 0.14f);

        // 페이지 그림
        GameObject pageObject = new GameObject("Page", typeof(RectTransform));
        pageObject.transform.SetParent(transform, false);
        pageRoot = pageObject.GetComponent<RectTransform>();
        pageRoot.sizeDelta = new Vector2(1920, 1080);

        Image picture = pageObject.AddComponent<Image>();
        picture.raycastTarget = false;

        // 건너뛰기 버튼 (오른쪽 위)
        GameObject skip = new GameObject("Skip", typeof(RectTransform));
        skip.transform.SetParent(transform, false);
        skipButton = skip.GetComponent<RectTransform>();
        skipButton.anchorMin = new Vector2(1f, 1f);
        skipButton.anchorMax = new Vector2(1f, 1f);
        skipButton.pivot = new Vector2(1f, 1f);
        skipButton.anchoredPosition = new Vector2(-20f, -20f);
        skipButton.sizeDelta = new Vector2(160f, 56f);

        Image skipImage = skip.AddComponent<Image>();
        skipImage.color = new Color(1f, 1f, 1f, 0.85f);

        MakeText(skip.transform, "건너뛰기 ▶▶", 28, new Color(0.2f, 0.2f, 0.25f));

        // 클릭 안내 (오른쪽 아래)
        clickHint = new GameObject("ClickHint", typeof(RectTransform));
        clickHint.transform.SetParent(transform, false);

        RectTransform hintRect = clickHint.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(1f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot = new Vector2(1f, 0f);
        hintRect.anchoredPosition = new Vector2(-20f, 20f);
        hintRect.sizeDelta = new Vector2(200f, 50f);

        MakeText(clickHint.transform, "클릭 ▶", 30, Color.white);
    }

    void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void MakeText(Transform parent, string message, int size, Color color)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        Stretch(textObject.GetComponent<RectTransform>());

        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = GameFont.Font;
        text.text = message;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }


    // 페이지, 컷
    // 페이지 그림 한 장을 크게 키워서 지금 컷이 화면(1920 x 1080)에 꽉 차게 함
    // 다음 컷으로 갈 때 그림이 부드럽게 움직이고 커졌다 작아졌다 함

    void ShowPage(int index)
    {
        StopAllCoroutines();
        cutMoving = false;
        pageIndex = index;
        cutIndex = -1;

        ComicPage page = comic.pages[index];

        Image picture = pageRoot.GetComponent<Image>();
        picture.sprite = page.page;
        picture.color = Color.white;

        pageWidth = page.page.rect.width;
        pageHeight = page.page.rect.height;

        pageRoot.anchorMin = new Vector2(0.5f, 0.5f);
        pageRoot.anchorMax = new Vector2(0.5f, 0.5f);
        pageRoot.pivot = new Vector2(0f, 1f); // 그림 왼쪽 위 기준
        pageRoot.sizeDelta = new Vector2(pageWidth, pageHeight);

        // 처음엔 페이지 전체가 보이게
        viewCenter = new Vector2(pageWidth / 2f, pageHeight / 2f);
        viewWidth = WholeWidth();
        ApplyView();

        NextCut();
    }

    // 페이지 전체가 화면에 들어오는 폭
    float WholeWidth()
    {
        float width = pageWidth;

        if (pageHeight * 16f / 9f > width)
        {
            width = pageHeight * 16f / 9f;
        }

        return width;
    }

    // 지금 보는 곳(viewCenter, viewWidth)에 맞게 그림 옮기고 키우기
    void ApplyView()
    {
        float scale = 1920f / viewWidth;

        pageRoot.localScale = new Vector3(scale, scale, 1f);
        pageRoot.anchoredPosition = new Vector2(-viewCenter.x * scale, viewCenter.y * scale);
    }

    void NextCut()
    {
        cutIndex++;

        ComicPage page = comic.pages[pageIndex];

        if (cutIndex < page.cuts.Count)
        {
            Rect cut = page.cuts[cutIndex];
            Vector2 center = new Vector2(cut.x + cut.width / 2f, cut.y + cut.height / 2f);

            // 컷이 16:9가 아니어도 컷 전체가 화면에 들어오게
            float width = cut.width;

            if (cut.height * 16f / 9f > width)
            {
                width = cut.height * 16f / 9f;
            }

            StartCoroutine(MoveView(center, width));
        }
        else
        {
            // 마지막 컷 다음: 페이지 전체 보여줌
            StartCoroutine(MoveView(new Vector2(pageWidth / 2f, pageHeight / 2f), WholeWidth()));
        }
    }

    // 한 프레임에 화면이 바뀌지 않도록 코루틴에서 여러 프레임에 걸쳐 다음 컷으로 이동한다.
    IEnumerator MoveView(Vector2 endCenter, float endWidth)
    {
        cutMoving = true;
        targetCenter = endCenter;
        targetWidth = endWidth;

        Vector2 startCenter = viewCenter;
        float startWidth = viewWidth;
        float time = 0f;

        while (time < moveTime)
        {
            time += Time.unscaledDeltaTime;
            float rate = time / moveTime;

            if (rate > 1f)
            {
                rate = 1f;
            }

            float smooth = rate * rate * (3f - 2f * rate); // 처음과 끝은 천천히

            viewCenter = Vector2.Lerp(startCenter, endCenter, smooth);
            viewWidth = Mathf.Lerp(startWidth, endWidth, smooth);
            ApplyView();
            yield return null;
        }

        viewCenter = endCenter;
        viewWidth = endWidth;
        ApplyView();
        cutMoving = false;
    }

    void Update()
    {
        // 테스트 중에 인스펙터에서 만화 바꾸면 처음부터
        if (nextScene == null && testComic != comic)
        {
            comic = testComic;

            if (comic != null && comic.pages.Count > 0)
            {
                ShowPage(0);
            }
        }

        if (Mouse.current == null || comic == null || comic.pages.Count == 0)
        {
            return;
        }

        // 클릭 안내 깜빡깜빡
        clickHint.SetActive(cutMoving == false && Time.unscaledTime % 1f < 0.6f);

        Mouse mouse = Mouse.current;
        bool click = mouse.leftButton.wasPressedThisFrame;
        bool overSkip = RectTransformUtility.RectangleContainsScreenPoint(
            skipButton, mouse.position.ReadValue(), null);

        if (click && overSkip)
        {
            skipPressed = true;
        }

        if (skipPressed)
        {
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                skipPressed = false;
                if (overSkip)
                    Finish();
            }

            return;
        }

        bool advanceKey = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (!click && !advanceKey)
        {
            return;
        }
        if (cutMoving)
        {
            StopAllCoroutines();
            viewCenter = targetCenter;
            viewWidth = targetWidth;
            ApplyView();
            cutMoving = false;
            return;
        }

        // 다음 컷 → (페이지 전체) → 다음 페이지 → 끝
        int cutCount = comic.pages[pageIndex].cuts.Count;

        if (cutIndex < cutCount - 1)
        {
            NextCut();
        }
        else if (cutIndex == cutCount - 1 && showWholePage)
        {
            NextCut(); // 페이지 전체
        }
        else if (pageIndex < comic.pages.Count - 1)
        {
            ShowPage(pageIndex + 1);
        }
        else
        {
            Finish();
        }
    }

    // 만화가 끝나면 예약한 목적지로 이동한다.
    void Finish()
    {
        // 테스트 중이면 처음부터 다시
        if (nextScene == null)
        {
            ShowPage(0);
            return;
        }

        SceneManager.LoadScene(nextScene);
    }
}
