using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Aplica un rol del tema a un elemento visual. Los prefabs conservan sus ajustes de tamaño.
[ExecuteAlways]
public class FangUiStyle : MonoBehaviour
{
    public enum Role { Surface, Title, Body, Caption, Rule, Focus, Section, Badge, Time, Command }
    [SerializeField] private FangUiTheme theme;
    [SerializeField] private Role role;
    [SerializeField] private Graphic graphic;
    [SerializeField] private float baseFontSize;
    private static readonly Dictionary<TMP_FontAsset, Material> outlined = new Dictionary<TMP_FontAsset, Material>();

    private static void ApplyOutline(TMP_Text label)
    {
        if (!Application.isPlaying || label.font == null || label.font.material == null) return;
        if (!outlined.TryGetValue(label.font, out var material) || material == null)
        {
            material = new Material(label.font.material) { name = "Fang · texto con sombra", hideFlags = HideFlags.HideAndDontSave };
            if (material.HasProperty("_OutlineWidth"))
            {
                material.SetFloat("_OutlineWidth", .12f);
                material.SetColor("_OutlineColor", new Color(.025f, .04f, .06f, .9f));
            }
            outlined[label.font] = material;
        }
        label.fontSharedMaterial = material;
    }

    public void Configure(FangUiTheme source, Role style, Graphic target)
    {
        theme = source;
        role = style;
        graphic = target;
        if (style == Role.Surface && target is Image surface)
        {
            var glass = surface.GetComponent<FangUiGlass>();
            if (glass == null) glass = surface.gameObject.AddComponent<FangUiGlass>();
            glass.Configure(source);
        }
        if (target is TMP_Text label) baseFontSize = label.fontSize;
        Apply();
    }

    private void OnEnable()
    {
        FangUiTheme.Changed += OnThemeChanged;
        Apply();
    }
    private void OnDisable() => FangUiTheme.Changed -= OnThemeChanged;
    private void OnThemeChanged(FangUiTheme source) { if (source == theme) Apply(); }
    private void OnValidate() => Apply();

    public void Apply()
    {
        if (!enabled) return;
        if (theme == null) return;
        if (graphic == null) graphic = GetComponent<Graphic>();
        if (graphic == null) return;
        if (graphic is TMP_Text label)
        {
            bool heading = role == Role.Title;
            if (baseFontSize <= 0) baseFontSize = label.fontSize;
            label.fontSize = baseFontSize * (heading ? theme.titleScale : role == Role.Caption || role == Role.Section ? theme.captionScale : theme.bodyScale);
            TMP_FontAsset font = heading ? theme.titleFont : theme.bodyFont;
            if (font != null) label.font = font;
            ApplyOutline(label);
            label.fontStyle = heading || role == Role.Section ? FontStyles.Bold : FontStyles.Normal;
            label.color = heading ? theme.title : role == Role.Section ? theme.gold : role == Role.Caption ? theme.muted : theme.text;
            if (role == Role.Badge) label.color = theme.focus;
            if (role == Role.Time) label.color = theme.atb;
            if (role == Role.Command) label.fontStyle = FontStyles.Bold;
            return;
        }
        if (graphic is Image image)
        {
            if (role == Role.Surface)
            {
                image.sprite = theme.softSurface;
                image.type = Image.Type.Sliced;
                image.color = theme.SurfaceColor;
                if (Application.IsPlaying(gameObject) && image.TryGetComponent<FangUiGlass>(out var glass))
                    glass.Configure(theme);
            }
            else if (role == Role.Rule)
            {
                image.sprite = theme.rule;
                image.color = theme.gold;
            }
            else if (role == Role.Focus) image.color = theme.focus;
        }
    }
}
