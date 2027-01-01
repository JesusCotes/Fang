using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Construcción común de las vistas compactas. Los datos pertenecen a cada sistema.
public static class FangUiCanvas
{
    private static FangUiTheme theme;
    public static FangUiTheme Theme => theme != null ? theme : (theme = Resources.Load<FangUiTheme>("UI/FangTheme/FangUiTheme"));

    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        return rect;
    }

    public static RectTransform Canvas(Transform parent, string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        EnsureEvents();
        return (RectTransform)go.transform;
    }

    public static void EnsureEvents()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("Fang UI EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        UnityEngine.Object.DontDestroyOnLoad(go);
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public static RectTransform Surface(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rect = Rect(name, parent, anchor, pivot, pos, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        rect.gameObject.AddComponent<FangUiStyle>().Configure(Theme, FangUiStyle.Role.Surface, image);
        return rect;
    }

    public static TextMeshProUGUI Label(Transform parent, string value, Vector2 anchor, Vector2 pivot,
        Vector2 pos, Vector2 size, float fontSize, FangUiStyle.Role role = FangUiStyle.Role.Body,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var rect = Rect("Texto", parent, anchor, pivot, pos, size);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = value;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        rect.gameObject.AddComponent<FangUiStyle>().Configure(Theme, role, label);
        return label;
    }

    public static void Rule(Transform parent, Vector2 pos, float width)
    {
        var rect = Rect("Línea", parent, Vector2.up, Vector2.up, pos, new Vector2(width, 2));
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        rect.gameObject.AddComponent<FangUiStyle>().Configure(Theme, FangUiStyle.Role.Rule, image);
    }

    public static Button Button(Transform parent, string value, Vector2 pos, Vector2 size, Action action)
    {
        var rect = Rect("Botón · " + value, parent, Vector2.up, Vector2.up, pos, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = Theme.softSurface;
        image.type = Image.Type.Sliced;
        image.color = Color.white;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = ButtonTint(false);
        colors.highlightedColor = ButtonTint(true);
        colors.selectedColor = ButtonTint(true);
        colors.pressedColor = ButtonTint(true);
        colors.disabledColor = new Color(.12f, .16f, .19f, .4f);
        button.colors = colors;
        var text = Label(rect, value, Vector2.zero, Vector2.zero, Vector2.zero, size, 18);
        var label = (RectTransform)text.transform;
        label.anchorMin = Vector2.zero; label.anchorMax = Vector2.one;
        label.offsetMin = new Vector2(12, 0); label.offsetMax = new Vector2(-8, 0);
        rect.gameObject.AddComponent<FangUiButtonFocus>().Configure();
        if (action != null) button.onClick.AddListener(() => action());
        return button;
    }

    private static Color ButtonTint(bool emphasized)
    {
        Color color = emphasized ? new Color(.18f, .25f, .29f) : Theme.surface;
        color.a = emphasized ? .30f : .25f;
        return color;
    }

    public static Button LineButton(Transform parent, string value, Vector2 pos, Vector2 size, Action action)
    {
        var button = Button(parent, value, pos, size, action);
        var image = button.GetComponent<Image>();
        image.sprite = null;
        image.type = Image.Type.Simple;
        var colors = button.colors;
        colors.normalColor = Color.clear;
        colors.highlightedColor = colors.selectedColor = new Color(.85f, .72f, .47f, .09f);
        colors.pressedColor = new Color(.85f, .72f, .47f, .18f);
        colors.disabledColor = Color.clear;
        button.colors = colors;
        var label = button.GetComponentInChildren<TMP_Text>();
        var rect = (RectTransform)label.transform;
        rect.offsetMin = new Vector2(22, 0);
        rect.offsetMax = new Vector2(-8, 0);
        button.GetComponent<FangUiButtonFocus>().Configure(underlineOnly: true, showMarker: true);
        return button;
    }

    public static void Emphasize(Button button, bool emphasized)
    {
        if (button == null) return;
        var focus = button.GetComponent<FangUiButtonFocus>();
        var colors = button.colors;
        bool line = focus != null && focus.UnderlineOnly;
        colors.normalColor = emphasized ? new Color(.85f, .72f, .47f, line ? .045f : .065f)
            : line ? Color.clear : ButtonTint(false);
        button.colors = colors;
        if (focus != null) focus.Emphasize(emphasized);
    }

    public static Image Blocker(Transform parent, float opacity)
    {
        var rect = Rect("Fondo modal", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(rect);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0, 0, 0, opacity);
        return image;
    }

    public static RectTransform Scroll(Transform parent, Vector2 pos, Vector2 size, float contentHeight)
    {
        var root = Rect("Desplazamiento", parent, Vector2.up, Vector2.up, pos, size);
        var scroll = root.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect("Área visible", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hitArea = viewport.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;
        var content = Rect("Contenido", viewport, Vector2.up, Vector2.up, Vector2.zero,
            new Vector2(size.x, Mathf.Max(size.y, contentHeight)));
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = contentHeight > size.y;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 28;
        return content;
    }

    public static void Focus(Button button)
    {
        if (button != null && button.isActiveAndEnabled && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
}
