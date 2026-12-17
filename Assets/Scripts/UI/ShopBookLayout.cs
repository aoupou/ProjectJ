// Apply가 호출되면 상점의 상품과 버튼을 책 모양 화면에 맞게 배치한다.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 상점 상세창을 새 공책 그림(Resources/ShopBook/left_book, right_book)으로 바꾸고
// 글자·버튼을 공책 안 네모 칸에 맞춰 옮김 (씬 수정 없음, StoreItemUi.Awake에서 부름)
//  위 작은 칸: 아이콘 / 그 옆: 이름
//  가운데 큰 칸: 컨셉 + 효과 설명
//  아래 칸: 가격, 보유 개수, 구매·나가기 버튼, 구매 메시지
public static class ShopBookLayout
{
    // 공책이 기울어져 있어서 칸마다 글자도 같이 기울임 (Place가 씀)
    static float tiltAngle;    // 기울기 (도, + 는 반시계)
    static Vector2 tiltCenter; // 이 칸 가운데를 중심으로 돌림 (그림 픽셀)

    public static void Apply(StoreItemUi window, Image icon, TMP_Text title, TMP_Text concept, TMP_Text detail,
                             TMP_Text price, TMP_Text haveCount, TMP_Text buyMessage)
    {
        RectTransform rect = window.GetComponent<RectTransform>();
        bool rightSide = rect.anchoredPosition.x > 0f; // 화면 오른쪽 창이면 스프링이 왼쪽인 책

        Sprite book;

        if (rightSide)
        {
            book = Resources.Load<Sprite>("ShopBook/right_book");
        }
        else
        {
            book = Resources.Load<Sprite>("ShopBook/left_book");
        }

        Image background = window.GetComponent<Image>();

        if (book == null || background == null)
        {
            return;
        }

        background.sprite = book;
        background.preserveAspect = true;

        // 그림 픽셀 → 창 안 위치로 바꾸는 배율 (그림이 창 안에 맞게 줄어든 만큼)
        float scale = Mathf.Min(rect.rect.width / book.rect.width, rect.rect.height / book.rect.height);
        Vector2 imageSize = new Vector2(book.rect.width, book.rect.height);

        // 네모 칸 위치 (그림 픽셀, 왼쪽 위 기준: x 시작, y 시작, x 끝, y 끝)
        Rect topBox;
        Rect titleBox;
        Rect middleBox;
        Rect bottomBox;

        // 칸 기울기 (그림에서 칸 윗선 기울기를 잰 값). 오른쪽 창 공책은 반시계, 왼쪽은 시계
        float topTilt = 4f;
        float middleTilt = 7f;
        float bottomTilt = 9.5f;

        if (!rightSide)
        {
            topTilt = -topTilt;
            middleTilt = -middleTilt;
            bottomTilt = -bottomTilt;
        }

        if (rightSide)
        {
            topBox = Rect.MinMaxRect(445, 80, 800, 285);
            titleBox = Rect.MinMaxRect(255, 80, 435, 285); // 스프링(왼쪽) 피해서
            middleBox = Rect.MinMaxRect(275, 320, 840, 625);
            bottomBox = Rect.MinMaxRect(340, 700, 855, 915);
        }
        else
        {
            topBox = Rect.MinMaxRect(290, 80, 640, 275);
            titleBox = Rect.MinMaxRect(650, 80, 900, 290);
            middleBox = Rect.MinMaxRect(245, 315, 815, 625);
            bottomBox = Rect.MinMaxRect(225, 695, 745, 915);
        }

        // 아이콘: 위 칸 가운데
        SetTilt(topTilt, topBox.center);

        if (icon != null)
        {
            float iconSize = Mathf.Min(topBox.width, topBox.height) * 0.85f;
            Place(icon.rectTransform, topBox.center, new Vector2(iconSize, iconSize), imageSize, scale);
            icon.preserveAspect = true;
        }

        // 이름: 아이콘 옆
        Text(title, titleBox, imageSize, scale, 28, 64, TextAlignmentOptions.Center);

        if (title != null)
        {
            title.textWrappingMode = TextWrappingModes.NoWrap; // 이름은 안 쪼개고 (포스트/잇 방지) 글자를 줄임. 줄바꿈(\n)은 그대로
        }

        // 컨셉(위 1/3) + 효과(아래 2/3): 가운데 큰 칸
        SetTilt(middleTilt, middleBox.center);
        Rect conceptBox = Rect.MinMaxRect(middleBox.xMin + 40, middleBox.yMin + 40, middleBox.xMax - 40, middleBox.yMin + middleBox.height * 0.47f);
        Rect detailBox = Rect.MinMaxRect(middleBox.xMin + 40, middleBox.yMin + middleBox.height * 0.5f, middleBox.xMax - 40, middleBox.yMax - 30);
        Text(concept, conceptBox, imageSize, scale, 24, 38, TextAlignmentOptions.Center);
        Text(detail, detailBox, imageSize, scale, 28, 40, TextAlignmentOptions.Center);

        // 아래 칸: 윗줄 가격·보유, 가운데 버튼, 아랫줄 메시지
        SetTilt(bottomTilt, bottomBox.center);
        bottomBox = Rect.MinMaxRect(bottomBox.xMin + 40, bottomBox.yMin + 42, bottomBox.xMax - 40, bottomBox.yMax - 25); // 테두리 선 안쪽만
        float rowHeight = bottomBox.height / 3f;
        Rect priceBox = Rect.MinMaxRect(bottomBox.xMin, bottomBox.yMin, bottomBox.center.x, bottomBox.yMin + rowHeight);
        Rect haveBox = Rect.MinMaxRect(bottomBox.center.x, bottomBox.yMin, bottomBox.xMax, bottomBox.yMin + rowHeight);
        Rect messageBox = Rect.MinMaxRect(bottomBox.xMin, bottomBox.yMax - rowHeight, bottomBox.xMax, bottomBox.yMax);
        Text(price, priceBox, imageSize, scale, 32, 48, TextAlignmentOptions.Center);
        Text(haveCount, haveBox, imageSize, scale, 30, 42, TextAlignmentOptions.Center);
        Text(buyMessage, messageBox, imageSize, scale, 28, 38, TextAlignmentOptions.Center);

        float buttonY = bottomBox.yMin + rowHeight * 1.5f;
        Vector2 buttonSize = new Vector2(bottomBox.width * 0.38f, rowHeight * 0.8f);

        foreach (Button button in window.GetComponentsInChildren<Button>(true))
        {
            if (button.onClick.GetPersistentEventCount() == 0)
            {
                continue;
            }

            string method = button.onClick.GetPersistentMethodName(0);

            if (method == "Buy")
            {
                Place(button.GetComponent<RectTransform>(), new Vector2(bottomBox.xMin + bottomBox.width * 0.27f, buttonY), buttonSize, imageSize, scale);
                ButtonText(button);
            }
            else if (method == "HideDetail")
            {
                Place(button.GetComponent<RectTransform>(), new Vector2(bottomBox.xMin + bottomBox.width * 0.73f, buttonY), buttonSize, imageSize, scale);
                ButtonText(button);
            }
        }
    }

    static void ButtonText(Button button) // 버튼 글자: 버튼 꽉 채우고 크게
    {
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);

        if (text == null)
        {
            return;
        }

        RectTransform rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        text.margin = Vector4.zero;
        text.enableAutoSizing = true;
        text.fontSizeMin = 24;
        text.fontSizeMax = 40;
        text.alignment = TextAlignmentOptions.Center;
    }

    static void SetTilt(float angle, Vector2 center)
    {
        tiltAngle = angle;
        tiltCenter = center;
    }

    // 그림 픽셀 위치(왼쪽 위 기준) → 창 가운데 기준 위치로 옮김 + 칸 기울기만큼 칸 가운데 중심으로 돌림
    static void Place(RectTransform target, Vector2 pixelCenter, Vector2 pixelSize, Vector2 imageSize, float scale)
    {
        // 칸 가운데에서 얼마나 떨어졌는지를 돌림 (그림 픽셀은 y가 아래로 커져서 부호 주의)
        float radian = tiltAngle * Mathf.Deg2Rad;
        Vector2 offset = pixelCenter - tiltCenter;
        float turnedX = offset.x * Mathf.Cos(radian) + offset.y * Mathf.Sin(radian);
        float turnedY = -offset.x * Mathf.Sin(radian) + offset.y * Mathf.Cos(radian);
        pixelCenter = tiltCenter + new Vector2(turnedX, turnedY);

        target.anchorMin = new Vector2(0.5f, 0.5f);
        target.anchorMax = new Vector2(0.5f, 0.5f);
        target.pivot = new Vector2(0.5f, 0.5f);
        target.localScale = Vector3.one;
        target.localRotation = Quaternion.Euler(0f, 0f, tiltAngle);
        target.anchoredPosition = new Vector2((pixelCenter.x - imageSize.x / 2f) * scale, (imageSize.y / 2f - pixelCenter.y) * scale);
        target.sizeDelta = pixelSize * scale;
    }

    static void Text(TMP_Text text, Rect box, Vector2 imageSize, float scale, float minSize, float maxSize, TextAlignmentOptions align)
    {
        if (text == null)
        {
            return;
        }

        Place(text.rectTransform, box.center, box.size, imageSize, scale);
        text.margin = Vector4.zero; // 씬에서 여백으로 위치 맞춰 둔 게 있어서 지움 (안 지우면 칸 밖으로 나감)
        text.enableAutoSizing = true; // 칸에 맞게 글자 크기 자동
        text.fontSizeMin = minSize;
        text.fontSizeMax = maxSize;
        text.alignment = align;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis; // 넘치면 ... 으로
        text.color = new Color(0.12f, 0.12f, 0.15f);
    }
}
