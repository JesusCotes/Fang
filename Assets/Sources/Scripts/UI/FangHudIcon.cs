using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Iconos de línea compartidos con la maqueta compacta.
public static class FangHudIcon
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Image Create(Transform parent, string icon, Vector2 position, float size, Color color)
    {
        var rect = FangUiCanvas.Rect("Icono · " + icon, parent, Vector2.up, Vector2.up,
            position, new Vector2(size, size));
        var image = rect.gameObject.AddComponent<Image>();
        Set(image, icon, color);
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    public static void Set(Image image, string icon, Color color)
    {
        if (!cache.TryGetValue(icon, out var sprite))
        {
            sprite = Resources.Load<Sprite>("UI/FangTheme/Icons/" + icon);
            cache[icon] = sprite;
        }
        image.sprite = sprite;
        image.color = color;
        image.enabled = sprite != null;
    }

    public static string ForCharacter(string name) =>
        name != null && name.IndexOf("Magus", System.StringComparison.OrdinalIgnoreCase) >= 0 ? "moon" : "sword";
}
