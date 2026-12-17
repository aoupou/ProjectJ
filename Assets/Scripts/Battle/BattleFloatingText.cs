// Battle이 전달한 피해량과 상태 문구를 캐릭터 머리 위에 표시한다. HP와 판정은 변경하지 않는다.

using System.Collections;
using TMPro;
using UnityEngine;

internal static class BattleFloatingText
{
    // Battle이 코루틴을 시작한다. 첫 프레임에 글자를 만들고 이후 프레임마다 위치와 투명도를 바꾼다.
    public static IEnumerator Show(Transform target, string message, Color color, float size, float height, float outline)
    {
        SpriteRenderer body = target.GetComponent<SpriteRenderer>();
        Vector3 position = target.position;

        if (body != null) // 그림 맨 위 = 머리
            position = new Vector3(body.bounds.center.x, body.bounds.max.y, target.position.z);

        position.y += height;

        GameObject textObject = new GameObject("DamageText");
        textObject.transform.position = position;

        TextMeshPro text = textObject.AddComponent<TextMeshPro>();
        text.text = message;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;       // 굵게
        text.outlineWidth = outline;  // 흰 테두리
        text.outlineColor = Color.white;

        MeshRenderer textRenderer = textObject.GetComponent<MeshRenderer>(); // 캐릭터·이펙트보다 앞에 그림
        textRenderer.sortingLayerName = "ui";
        textRenderer.sortingOrder = 30;

        Vector3 start = text.transform.position;
        float time = 0f;

        while (time < 1f)
        {
            time += Time.deltaTime;
            text.transform.position = start + Vector3.up * (time * 0.3f);
            text.alpha = 1f - time;

            // 처음 0.15초: 크게 튀어나왔다가 원래 크기로
            float pop = 1f;

            if (time < 0.15f)
                pop = 2.3f - (time / 0.15f) * 1.3f;

            text.transform.localScale = new Vector3(pop, pop, 1f);
            yield return null;
        }

        Object.Destroy(textObject);
    }
}
