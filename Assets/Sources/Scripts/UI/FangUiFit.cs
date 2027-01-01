using UnityEngine;

// Ajusta ventanas de exploración al área segura manteniendo su escala de referencia.
[DisallowMultipleComponent]
public sealed class FangUiFit : MonoBehaviour
{
    private RectTransform rect, parent;
    private bool bottom;
    private float margin;
    private Rect lastSafe;
    private Vector2 lastParent, lastSize;
    private bool configured;

    public void Configure(bool alignBottom, float padding)
    {
        bottom = alignBottom;
        margin = Mathf.Max(0, padding);
        configured = true;
        Apply();
    }

    private void LateUpdate()
    {
        if (configured) Apply();
    }

    private void Apply()
    {
        if (rect == null) rect = (RectTransform)transform;
        if (parent == null) parent = rect.parent as RectTransform;
        if (parent == null || parent.rect.width <= 0 || parent.rect.height <= 0) return;
        Rect safe = Screen.safeArea;
        Vector2 parentSize = parent.rect.size, size = rect.sizeDelta;
        if (safe == lastSafe && parentSize == lastParent && size == lastSize) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.min, null, out var min) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, null, out var max)) return;
        lastSafe = safe; lastParent = parentSize; lastSize = size;
        float scale = Mathf.Min(1, (max.x - min.x - 2 * margin) / Mathf.Max(1, size.x),
            (max.y - min.y - 2 * margin) / Mathf.Max(1, size.y));
        scale = Mathf.Max(.01f, scale);
        rect.localScale = Vector3.one * scale;
        Vector2 anchor = parent.rect.min + Vector2.Scale(parentSize, rect.anchorMin);
        rect.anchoredPosition = new Vector2((min.x + max.x) * .5f - anchor.x,
            bottom ? min.y + margin - anchor.y : (min.y + max.y) * .5f - anchor.y);
    }
}
