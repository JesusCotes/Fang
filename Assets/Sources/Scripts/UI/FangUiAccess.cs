using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Mantiene el tamaño de los prefabs en escritorio y amplía los controles compactos.
public static class FangUiSizing
{
    public static bool Touch => Input.touchSupported || Application.isMobilePlatform || (Application.isEditor && FangUiCanvas.Theme.previewTouch);
    public static float Scale => Mathf.Sqrt(Screen.width / 1280f * (Screen.height / 720f));
    public static bool Compact => Touch || Scale < 1;
    public static float HitHeight => Compact ? Mathf.Clamp(44 / Mathf.Max(.1f, Scale), Touch ? 44 : 40, 60) : 0;

    public static void Menu(RectTransform root, Button[] buttons)
    {
        if (!Compact || buttons == null || buttons.Length == 0) return;
        float zoom = Scale < 1 ? 1.15f : 1;
        root.localScale = Vector3.one * zoom;
        float offset = 0;
        int rows = Mathf.Min(buttons.Length, 4);
        for (int i = 0; i < buttons.Length; i++)
        {
            var r = (RectTransform)buttons[i].transform;
            float delta = Mathf.Max(0, HitHeight / zoom - r.sizeDelta.y);
            r.anchoredPosition += Vector2.down * offset;
            r.sizeDelta += Vector2.up * delta;
            foreach (RectTransform child in r)
                if (child.anchorMin == Vector2.up && child.anchorMax == Vector2.up && child.GetComponent<Image>() != null)
                    child.anchoredPosition += Vector2.down * (delta * .5f);
            if (i < rows || i == buttons.Length - 1) offset += delta;
            var text = r.GetComponentInChildren<TMP_Text>(true);
            if (text != null && text.enableAutoSizing) text.fontSizeMax = Mathf.Max(15, text.fontSizeMax);
        }
        root.sizeDelta += Vector2.up * offset;
    }

    public static void Increase(Button button, float limit)
    {
        if (!Compact || button == null) return;
        var r = (RectTransform)button.transform;
        float delta = Mathf.Max(0, Mathf.Min(limit, HitHeight) - r.sizeDelta.y);
        r.sizeDelta += Vector2.up * delta;
        r.anchoredPosition += Vector2.up * (delta * .5f);
    }
}

// Solo para paneles anclados al borde. Los indicadores de mundo conservan su proyección.
public sealed class FangUiAccess : MonoBehaviour
{
    private RectTransform rect;
    private Vector2 original;
    private FangUiMotion motion;
    private void Awake()
    {
        rect = (RectTransform)transform;
        original = rect.anchoredPosition;
        motion = GetComponent<FangUiMotion>();
    }
    private void LateUpdate()
    {
        var canvas = rect.parent as RectTransform;
        if (canvas == null || Screen.width == 0 || Screen.height == 0) return;
        var safe = Screen.safeArea;
        var inset = safe.min - Vector2.Scale(rect.anchorMin, new Vector2(Screen.width, Screen.height) - safe.size);
        rect.anchoredPosition = original + (motion != null && motion.isActiveAndEnabled ? Vector2.down * motion.Offset : Vector2.zero) + Vector2.Scale(inset,
            new Vector2(canvas.rect.width / Screen.width, canvas.rect.height / Screen.height));
    }
}
