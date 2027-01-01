using TMPro;
using UnityEngine;
using System;

// Fuente compartida de los estilos visuales de Fang.
[CreateAssetMenu(menuName = "Fang/UI/Tema compacto", fileName = "FangUiTheme")]
public class FangUiTheme : ScriptableObject
{
    public static event Action<FangUiTheme> Changed;
    [Tooltip("Simula los controles táctiles al abrir las vistas en el Editor.")]
    public bool previewTouch;
    [Header("Color")]
    public Color surface = new Color32(7, 15, 23, 255);
    [Range(0f, 1f)] public float surfaceOpacity = .68f;
    [Header("Fondo desenfocado")]
    public bool blurEnabled = true;
    [Range(0f, 24f)] public float blurRadius = 8f;
    public Color title = new Color32(243, 229, 199, 255);
    public Color text = new Color32(243, 229, 199, 255);
    public Color muted = new Color32(170, 183, 186, 255);
    public Color gold = new Color32(217, 184, 120, 255);
    public Color focus = new Color32(142, 228, 238, 255);
    public Color health = new Color32(113, 201, 154, 255);
    public Color mana = new Color32(101, 185, 232, 255);
    public Color atb = new Color32(237, 191, 99, 255);

    [Header("Tipografía")]
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;
    [Range(.8f, 1.3f)] public float titleScale = 1;
    [Range(.8f, 1.3f)] public float bodyScale = 1;
    [Range(.8f, 1.3f)] public float captionScale = 1;

    [Header("Recursos")]
    public Sprite softSurface;
    public Sprite rule;
    public Sprite solid;

    public Color SurfaceColor
    {
        get
        {
            Color color = surface;
            color.a = surfaceOpacity;
            return color;
        }
    }

    // Permite actualizar las vistas al ajustar el tema durante la ejecución.
    public void RefreshViews() => Changed?.Invoke(this);

#if UNITY_EDITOR
    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall -= NotifyEditor;
        UnityEditor.EditorApplication.delayCall += NotifyEditor;
    }

    private void NotifyEditor()
    {
        if (this != null) RefreshViews();
    }
#endif
}
