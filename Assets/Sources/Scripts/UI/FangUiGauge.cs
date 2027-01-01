using UnityEngine;
using UnityEngine.UI;

// Barra visual reutilizable. El sistema que posee los datos entrega el progreso.
public class FangUiGauge : MonoBehaviour
{
    public enum Kind { Health, Mana, Atb }
    [SerializeField] private FangUiTheme theme;
    [SerializeField] private Kind kind;
    [SerializeField] private Image fill;
    [SerializeField, Range(0f, 1f)] private float progress = 1f;

    public void Configure(FangUiTheme source, Kind type, Image fillImage)
    {
        theme = source;
        kind = type;
        fill = fillImage;
        Apply();
    }

    public void SetProgress(float value)
    {
        progress = Mathf.Clamp01(value);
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

    private void Apply()
    {
        if (fill == null || theme == null) return;
        fill.color = kind == Kind.Health ? theme.health : kind == Kind.Mana ? theme.mana : theme.atb;
        fill.fillAmount = progress;
    }
}
