// Battle이 다음 페이즈를 시작할 때 Play를 호출해 전환 안내를 보여 준다.

using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class PhaseTwoBanner : MonoBehaviour
{
    [SerializeField, Min(0f)] private float slideDuration = 3f;
    [SerializeField, Min(0f)] private float holdDuration = 1f;

    public IEnumerator Play()
    {
        RectTransform banner = (RectTransform)transform;
        RectTransform canvas = (RectTransform)banner.parent;
        gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();

        // The banner is center-anchored. Start with its bottom above the canvas.
        Vector2 aboveScreen = Vector2.up * ((canvas.rect.height + banner.rect.height) * 0.5f + 1f);
        banner.anchoredPosition = aboveScreen;

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            banner.anchoredPosition = Vector2.Lerp(aboveScreen, Vector2.zero, elapsed / slideDuration);
        }

        banner.anchoredPosition = Vector2.zero;
        elapsed = 0f;
        while (elapsed < holdDuration)
        {
            yield return null;
            if (Mouse.current?.leftButton.wasPressedThisFrame == true ||
                Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true)
                break;

            elapsed += Time.unscaledDeltaTime;
        }

        gameObject.SetActive(false);
    }
}
