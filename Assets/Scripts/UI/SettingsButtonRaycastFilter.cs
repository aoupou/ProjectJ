// Unity가 클릭 대상을 찾을 때 우선 버튼과 설정 창의 상태를 보고 클릭을 통과시킬지 정한다.

using UnityEngine;
using UnityEngine.UI;

public sealed class SettingsButtonRaycastFilter : MonoBehaviour, ICanvasRaycastFilter
{
    [SerializeField] private Button[] priorityButtons;
    [SerializeField] private GameObject settingsWindow;

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (!isActiveAndEnabled || priorityButtons == null ||
            (settingsWindow != null && settingsWindow.activeInHierarchy))
            return true;

        foreach (Button button in priorityButtons)
        {
            if (button == null || !button.isActiveAndEnabled || !button.IsInteractable())
                continue;

            Graphic graphic = button.targetGraphic;
            if (graphic != null && graphic.isActiveAndEnabled && graphic.raycastTarget &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    graphic.rectTransform, screenPoint, eventCamera, graphic.raycastPadding) &&
                graphic.Raycast(screenPoint, eventCamera))
                return false;
        }

        return true;
    }
}
