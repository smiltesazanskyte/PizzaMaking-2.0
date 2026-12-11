using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class PosterButtonGraphic : MaskableGraphic, ICanvasRaycastFilter,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField, Range(0f, .5f)] float cornerRadius = .25f;
    [SerializeField] Texture2D desktopCursor;
    [SerializeField] Vector2 cursorHotspot;

    const int SegmentsPerCorner = 8;
    bool showingHand;

    float Radius(Rect rect) => Mathf.Min(rect.width, rect.height) * cornerRadius;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        float radius = Radius(rect);
        var inner = new Vector2(rect.width * .5f - radius, rect.height * .5f - radius);
        mesh.AddVert(rect.center, color, Vector2.zero);

        for (int corner = 0; corner < 4; corner++)
        {
            var center = rect.center + new Vector2(corner == 0 || corner == 3 ? inner.x : -inner.x,
                corner < 2 ? inner.y : -inner.y);
            for (int segment = 0; segment <= SegmentsPerCorner; segment++)
            {
                float angle = (corner + (float)segment / SegmentsPerCorner) * Mathf.PI * .5f;
                var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                mesh.AddVert(point, color, Vector2.zero);
            }
        }

        int count = mesh.currentVertCount - 1;
        for (int index = 1; index <= count; index++)
            mesh.AddTriangle(0, index % count + 1, index);
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        var rect = rectTransform.rect;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint,
                eventCamera, out var localPoint) || !rect.Contains(localPoint))
            return false;

        float radius = Radius(rect);
        var offset = localPoint - rect.center;
        var corner = new Vector2(Mathf.Max(0f, Mathf.Abs(offset.x) - rect.width * .5f + radius),
            Mathf.Max(0f, Mathf.Abs(offset.y) - rect.height * .5f + radius));
        return corner.sqrMagnitude <= radius * radius;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (desktopCursor == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay ||
            Cursor.lockState != CursorLockMode.None || !GetComponent<Button>().IsInteractable())
            return;

        Cursor.SetCursor(desktopCursor, cursorHotspot, CursorMode.Auto);
        showingHand = true;
    }

    public void OnPointerExit(PointerEventData eventData) => RestoreCursor();

    protected override void OnDisable()
    {
        RestoreCursor();
        var events = EventSystem.current;
        if (events != null && !events.alreadySelecting && events.currentSelectedGameObject == gameObject)
            events.SetSelectedGameObject(null);

        base.OnDisable();
    }

    void RestoreCursor()
    {
        if (!showingHand)
            return;

        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        showingHand = false;
    }
}
