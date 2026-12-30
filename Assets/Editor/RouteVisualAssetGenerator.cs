using System.IO;
using UnityEditor;
using UnityEngine;

public static class RouteVisualAssetGenerator
{
    private const string Folder = "Assets/Resources/UI/Icons";
    private static readonly Color32 Ink = ColorFromRgb(25, 34, 48), Shade = ColorFromRgb(49, 65, 78),
        Gold = ColorFromRgb(210, 151, 66), Light = ColorFromRgb(255, 218, 125), Teal = ColorFromRgb(46, 136, 145),
        Bright = ColorFromRgb(91, 195, 190), Skin = ColorFromRgb(225, 164, 113);
    private static Color32 ColorFromRgb(byte r, byte g, byte b) => new Color32(r, g, b, 255);
    private static Texture2D canvas;

    [MenuItem("Tools/Fang/Route Art/Generate Missing Assets")]
    public static void GenerateMissing() => GenerateAssets(false);

    [MenuItem("Tools/Fang/Route Art/Regenerate Existing Sprites")]
    private static void Regenerate()
    {
        if (EditorUtility.DisplayDialog("Regenerate Route Sprites",
            "This overwrites the Llave, Insignia, Exploradora and Marcador PNGs. Scenes and .meta files are preserved.",
            "Regenerate", "Cancel")) GenerateAssets(true);
    }

    private static void GenerateAssets(bool overwrite)
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play Mode before generating art.");
        Directory.CreateDirectory(Folder);
        Create("Llave", 32, 32, DrawKey, overwrite);
        Create("Insignia", 32, 32, DrawBadge, overwrite);
        Create("Exploradora", 32, 48, DrawExplorer, overwrite);
        Create("Marcador", 16, 16, DrawMarker, overwrite);
    }

    private static void Create(string name, int width, int height, System.Action draw, bool overwrite)
    {
        string path = Folder + "/" + name + ".png";
        bool exists = File.Exists(path);
        if (exists && !overwrite) return;
        byte[] png;
        canvas = new Texture2D(width, height, TextureFormat.RGBA32, false);
        try
        {
            canvas.SetPixels32(new Color32[width * height]);
            draw();
            canvas.Apply();
            png = canvas.EncodeToPNG();
        }
        finally
        {
            Object.DestroyImmediate(canvas);
            canvas = null;
        }
        File.WriteAllBytes(path, png);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        // Existing assets retain their GUID and import settings.
        if (exists) return;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = name == "Exploradora" ? 26 : 32;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }
    private static void Pixel(int x, int y, Color32 color)
    {
        if (x >= 0 && x < canvas.width && y >= 0 && y < canvas.height)
            canvas.SetPixel(x, canvas.height - 1 - y, color);
    }
    private static void Rect(int x, int y, int w, int h, Color32 color)
    {
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++) Pixel(i, j, color);
    }
    private static void Circle(int x, int y, int r, Color32 color)
    {
        for (int j = -r; j <= r; j++)
            for (int i = -r; i <= r; i++)
                if (i * i + j * j <= r * r) Pixel(x + i, y + j, color);
    }
    private static void DrawKey()
    {
        Rect(11, 13, 17, 7, Ink); Rect(12, 15, 15, 3, Gold);
        Rect(21, 17, 7, 8, Ink); Rect(23, 17, 3, 6, Gold);
        Rect(16, 17, 5, 5, Ink); Rect(17, 17, 3, 3, Gold);
        Circle(9, 16, 8, Ink); Circle(9, 16, 6, Gold);
        Circle(9, 16, 3, Ink); Circle(9, 16, 2, ColorFromRgb(70, 86, 96));
        Rect(6, 11, 5, 2, Light); Rect(16, 15, 6, 1, Light);
    }
    private static void DrawBadge()
    {
        for (int y = 3; y <= 28; y++)
        {
            int half = y < 8 ? 7 + y / 2 : y < 19 ? 11 : 11 - (y - 18);
            Rect(16 - half, y, half * 2, 1, Ink);
            if (y >= 5 && y <= 25 && half > 3) Rect(18 - half, y, half * 2 - 4, 1, Gold);
            if (y >= 8 && y <= 22 && half > 5) Rect(20 - half, y, half * 2 - 8, 1, Teal);
        }
        Rect(14, 10, 4, 10, Light); Rect(11, 13, 10, 4, Light);
        Rect(9, 6, 10, 2, Light);
    }
    private static void DrawExplorer()
    {
        Rect(9, 42, 15, 3, Ink);
        Rect(10, 35, 6, 9, Ink); Rect(18, 35, 6, 9, Ink);
        Rect(11, 36, 4, 5, Shade); Rect(19, 36, 4, 5, Shade);
        Rect(6, 22, 21, 15, Ink); Rect(8, 23, 17, 12, Teal);
        Rect(9, 27, 15, 3, Gold); Rect(15, 27, 4, 4, Light);
        Rect(4, 24, 5, 10, Ink); Rect(5, 25, 3, 6, Bright);
        Rect(25, 24, 5, 10, Ink); Rect(26, 25, 3, 6, Bright);
        Circle(16, 15, 11, Ink); Circle(16, 15, 9, Teal);
        Rect(10, 12, 13, 10, Ink); Rect(12, 13, 9, 8, Skin);
        Rect(13, 16, 2, 2, Ink); Rect(19, 16, 2, 2, Ink);
        Rect(8, 8, 15, 4, Teal); Rect(10, 7, 10, 2, Bright);
        Rect(8, 21, 17, 3, Gold); Rect(21, 23, 4, 8, Gold);
    }
    private static void DrawMarker()
    {
        for (int y = 1; y < 15; y++)
        {
            int half = 7 - Mathf.Abs(8 - y);
            if (half < 1) continue;
            Rect(8 - half, y, half * 2 + 1, 1, Ink);
            if (half > 2) Rect(9 - half, y, half * 2 - 1, 1, Gold);
        }
        Rect(7, 5, 3, 5, Ink); Rect(7, 11, 3, 2, Ink);
        Pixel(5, 6, Light);
    }
}
