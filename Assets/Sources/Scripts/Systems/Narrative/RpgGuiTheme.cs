using UnityEngine;

// Estilos compartidos por el diálogo y el diario de exploración.
public static class RpgGuiTheme
{
    public static readonly Color Background = new Color(.035f, .055f, .09f, .98f);
    public static readonly Color Surface = new Color(.075f, .105f, .15f, 1f);
    public static readonly Color Edge = new Color(.22f, .29f, .35f, 1f);
    public static readonly Color Gold = new Color(1f, .79f, .40f, 1f);
    public static readonly Color Teal = new Color(.35f, .79f, .80f, 1f);
    public static readonly Color Text = new Color(.91f, .94f, .96f, 1f);
    public static readonly Color Muted = new Color(.62f, .70f, .76f, 1f);

    private static GUIStyle title, body, small, heading, button, selected, badge;
    private static Texture2D normalTexture, hoverTexture, selectedTexture;
    private static GUISkin scrollSkin;

    public static GUIStyle Title { get { Ensure(); return title; } }
    public static GUIStyle Body { get { Ensure(); return body; } }
    public static GUIStyle Small { get { Ensure(); return small; } }
    public static GUIStyle Heading { get { Ensure(); return heading; } }
    public static GUIStyle Button { get { Ensure(); return button; } }
    public static GUIStyle Selected { get { Ensure(); return selected; } }
    public static GUIStyle Badge { get { Ensure(); return badge; } }

    private static void Ensure()
    {
        if (body != null) return;
        Font display = Resources.Load<Font>("Fonts/Jersey15-Regular");
        body = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = false };
        body.normal.textColor = Text;
        small = new GUIStyle(body) { fontSize = 14, wordWrap = true };
        small.normal.textColor = Muted;
        title = new GUIStyle(body) { font = display != null ? display : body.font, fontSize = 34, wordWrap = false };
        title.normal.textColor = Gold;
        heading = new GUIStyle(body) { fontSize = 19, fontStyle = FontStyle.Bold };
        heading.normal.textColor = Gold;
        normalTexture = Solid(Surface);
        hoverTexture = Solid(new Color(.13f, .21f, .27f, 1f));
        selectedTexture = Solid(new Color(.13f, .24f, .27f, 1f));
        button = new GUIStyle(GUI.skin.button)
        {
            font = body.font, fontSize = 16, alignment = TextAnchor.MiddleLeft, wordWrap = false,
            padding = new RectOffset(12, 10, 4, 4), border = new RectOffset()
        };
        button.normal.background = normalTexture;
        button.hover.background = hoverTexture;
        button.active.background = selectedTexture;
        button.normal.textColor = Text;
        button.hover.textColor = Gold;
        button.active.textColor = Gold;
        button.focused.textColor = Text;
        selected = new GUIStyle(button);
        selected.normal.background = selectedTexture;
        selected.normal.textColor = Gold;
        badge = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        badge.normal.textColor = Background;
    }

    private static Texture2D Solid(Color color)
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    public static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    public static void Panel(Rect rect)
    {
        Fill(new Rect(rect.x + 3, rect.y + 4, rect.width, rect.height), new Color(0, 0, 0, .35f));
        Fill(rect, Edge);
        Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), Background);
        Fill(new Rect(rect.x, rect.y, rect.width, 2), Gold);
    }

    public static void Icon(Rect rect, Sprite sprite)
    {
        if (sprite == null || sprite.texture == null) return;
        var r = sprite.textureRect;
        var t = sprite.texture;
        GUI.DrawTextureWithTexCoords(rect, t, new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height));
    }

    public static Vector2 BeginScroll(Rect viewport, Vector2 position, Rect content)
    {
        Ensure();
        GUISkin original = GUI.skin;
        if (scrollSkin == null)
        {
            scrollSkin = Object.Instantiate(original);
            scrollSkin.hideFlags = HideFlags.HideAndDontSave;
            var bar = new GUIStyle { fixedWidth = 8, margin = new RectOffset(4, 0, 0, 0) };
            bar.normal.background = Solid(Edge);
            var thumb = new GUIStyle { fixedWidth = 8 };
            thumb.normal.background = Solid(Teal);
            thumb.hover.background = selectedTexture;
            var empty = new GUIStyle { fixedWidth = 0, fixedHeight = 0, margin = new RectOffset() };
            scrollSkin.verticalScrollbar = bar;
            scrollSkin.verticalScrollbarThumb = thumb;
            scrollSkin.verticalScrollbarUpButton = empty;
            scrollSkin.verticalScrollbarDownButton = empty;
        }
        GUI.skin = scrollSkin;
        Vector2 result = GUI.BeginScrollView(viewport, position, content);
        GUI.skin = original;
        return result;
    }
}
