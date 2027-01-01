using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Registra superficies visibles para que URP capture la escena solo cuando hace falta.
[RequireComponent(typeof(Image))]
public class FangUiGlass : MonoBehaviour
{
    private static readonly HashSet<FangUiGlass> active = new HashSet<FangUiGlass>();
    private static Material glassMaterial;
    private static bool hooked;
    private static readonly int BlurReady = Shader.PropertyToID("_FangUiBlurReady");
    [SerializeField] private FangUiTheme theme;
    private Image image;
    private Material original;

    public static bool TryGetRadius(out float radius)
    {
        foreach (var item in active)
        {
            if (item != null && item.theme != null && item.theme.blurEnabled &&
                item.theme.blurRadius > 0 && item.image != null && item.image.canvas != null &&
                item.image.canvas.isActiveAndEnabled)
            {
                radius = item.theme.blurRadius;
                return true;
            }
        }
        radius = 0;
        return false;
    }

    public void Configure(FangUiTheme source)
    {
        theme = source;
        ApplyMaterial();
    }

    private void OnEnable()
    {
        if (!Application.isPlaying) return;
        if (!hooked) { RenderPipelineManager.beginContextRendering += BeginRendering; hooked = true; }
        image = GetComponent<Image>();
        original = image.material;
        active.Add(this);
        FangUiTheme.Changed += OnThemeChanged;
        ApplyMaterial();
    }

    private void OnDisable()
    {
        active.Remove(this);
        FangUiTheme.Changed -= OnThemeChanged;
        if (image != null && original != null) image.material = original;
    }

    private void OnThemeChanged(FangUiTheme source) { if (source == theme) ApplyMaterial(); }

    private static void BeginRendering(ScriptableRenderContext context, List<Camera> cameras)
    {
        Shader.SetGlobalFloat(BlurReady, 0);
    }

    public static void MarkBlurReady() => Shader.SetGlobalFloat(BlurReady, 1);

    private void ApplyMaterial()
    {
        if (!Application.isPlaying || image == null) return;
        if (glassMaterial == null) glassMaterial = Resources.Load<Material>("UI/FangTheme/Glass");
        image.material = theme != null && theme.blurEnabled && theme.blurRadius > 0 && glassMaterial != null
            ? glassMaterial : original;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        if (hooked) RenderPipelineManager.beginContextRendering -= BeginRendering;
        hooked = false;
        active.Clear(); glassMaterial = null;
        Shader.SetGlobalFloat(BlurReady, 0);
    }
}
