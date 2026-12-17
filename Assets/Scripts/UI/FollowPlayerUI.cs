// 플레이어가 움직인 다음 LateUpdate에서 플레이어 위치에 맞게 UI 패널을 옮긴다.

using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class FollowPlayerUI : MonoBehaviour
{
    [SerializeField] private Transform player;

    private RectTransform panel;
    private Canvas canvas;

    private void Awake()
    {
        panel = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
    }

    private void LateUpdate()
    {
        if (player == null || canvas == null || panel.parent is not RectTransform parent)
            return;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Camera worldCamera = uiCamera != null ? uiCamera : Camera.main;
        if (worldCamera == null)
            return;

        Vector3 screenPoint = worldCamera.WorldToScreenPoint(player.position);
        if (screenPoint.z <= 0 ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent, screenPoint, uiCamera, out Vector2 playerPoint))
            return;

        Vector3 panelPosition = new Vector3(playerPoint.x, playerPoint.y, panel.localPosition.z);
        panel.localPosition = panelPosition;

        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, panel);
        Rect area = parent.rect;
        panelPosition.x += Mathf.Max(0f, area.xMin - bounds.min.x) - Mathf.Max(0f, bounds.max.x - area.xMax);
        panelPosition.y += Mathf.Max(0f, area.yMin - bounds.min.y) - Mathf.Max(0f, bounds.max.y - area.yMax);
        panel.localPosition = panelPosition;
    }
}
