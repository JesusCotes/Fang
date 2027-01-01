using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Crea únicamente recursos nuevos. Una segunda ejecución conserva los ya creados.
public static class FangUiFoundationBuilder
{
    private const string Root = "Assets/Resources/UI/FangTheme";
    private const string ScenePath = "Assets/Scenes/UI/UICompactFoundationTest.unity";
    private const string PreviewPath = "Assets/Scenes/UI/FangUiPreview.png";

    [MenuItem("Tools/Fang/UI/Crear base compacta")]
    public static void CreateFoundation()
    {
        Directory.CreateDirectory(Root + "/Prefabs");
        AssetDatabase.Refresh();
        Sprite surface = CreateSprite(Root + "/SoftSurface.png", 256, 128, true);
        Sprite rule = CreateSprite(Root + "/Rule.png", 128, 4, false);
        Sprite solid = CreateSolidSprite();
        TMP_FontAsset serif = CreateTitleFont();
        var theme = AssetDatabase.LoadAssetAtPath<FangUiTheme>(Root + "/FangUiTheme.asset");
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<FangUiTheme>();
            theme.titleFont = serif;
            theme.bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            theme.softSurface = surface;
            theme.rule = rule;
            theme.solid = solid;
            AssetDatabase.CreateAsset(theme, Root + "/FangUiTheme.asset");
        }
        else if (theme.solid == null)
        {
            theme.solid = solid;
            EditorUtility.SetDirty(theme);
        }
        CreatePrefabs(theme);
        if (!File.Exists(ScenePath)) CreatePreviewScene(theme);
        AddPreviewGauges(theme);
        AssetDatabase.SaveAssets();
        Debug.Log("Base UI de Fang disponible en " + Root + " y " + ScenePath);
    }

    private static Sprite CreateSolidSprite()
    {
        const string path = Root + "/Solid.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;
        var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var pixels = new Color32[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static TMP_FontAsset CreateTitleFont()
    {
        string path = Root + "/LibreBaskerville SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;
        var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/LibreBaskerville.ttf");
        if (font == null) throw new InvalidOperationException("No se encontró Libre Baskerville.");
        var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
        if (asset == null) throw new InvalidOperationException("No se pudo crear la fuente TMP.");
        asset.name = "LibreBaskerville SDF";
        AssetDatabase.CreateAsset(asset, path);
        if (asset.material != null) AssetDatabase.AddObjectToAsset(asset.material, asset);
        if (asset.atlasTexture != null) AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789ÁÉÍÓÚÜÑáéíóúüñ¿?¡!.,:;·–×/+-");
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static Sprite CreateSprite(string path, int width, int height, bool surface)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float alpha;
            if (surface)
            {
                float edgeX = Mathf.Min(x, width - 1 - x) / 18f;
                float edgeY = Mathf.Min(y, height - 1 - y) / 12f;
                alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(edgeX, edgeY)));
            }
            else alpha = Mathf.Clamp01(1f - (float)x / (width - 1));
            pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        if (surface) importer.spriteBorder = new Vector4(24, 16, 24, 16);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot,
        Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static Image Surface(Transform parent, string name, FangUiTheme theme,
        Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rect = Rect(name, parent, anchor, pivot, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        rect.gameObject.AddComponent<FangUiStyle>().Configure(theme, FangUiStyle.Role.Surface, image);
        return image;
    }

    private static TextMeshProUGUI Label(Transform parent, string text, FangUiTheme theme,
        FangUiStyle.Role role, int size, Vector2 position, Vector2 dimensions)
    {
        var rect = Rect(text, parent, new Vector2(0, 1), new Vector2(0, 1), position, dimensions);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.overflowMode = TextOverflowModes.Overflow;
        rect.gameObject.AddComponent<FangUiStyle>().Configure(theme, role, label);
        return label;
    }

    private static void Rule(Transform parent, FangUiTheme theme, Vector2 position, float width)
    {
        var rect = Rect("Línea", parent, new Vector2(0, 1), new Vector2(0, 1), position, new Vector2(width, 2));
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        rect.gameObject.AddComponent<FangUiStyle>().Configure(theme, FangUiStyle.Role.Rule, image);
    }

    private static Button ActionButton(Transform parent, FangUiTheme theme, string title, Vector2 position)
    {
        var rect = Rect("Acción", parent, new Vector2(0, 1), new Vector2(0, 1), position, new Vector2(210, 38));
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = theme.softSurface;
        image.type = Image.Type.Sliced;
        image.color = new Color(theme.gold.r, theme.gold.g, theme.gold.b, .16f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1, 1, 1, .85f);
        colors.selectedColor = new Color(1, .9f, .7f, 1);
        colors.pressedColor = new Color(1, .8f, .5f, 1);
        button.colors = colors;
        Label(rect, title, theme, FangUiStyle.Role.Body, 19, new Vector2(12, 0), new Vector2(190, 38));
        return button;
    }

    private static void CreatePrefabs(FangUiTheme theme)
    {
        var root = Surface(null, "Superficie compacta", theme, new Vector2(.5f, .5f),
            new Vector2(.5f, .5f), Vector2.zero, new Vector2(320, 140)).gameObject;
        SavePrefab(root, Root + "/Prefabs/CompactSurface.prefab");
        var temp = new GameObject("Título", typeof(RectTransform));
        Label(temp.transform, "Título", theme, FangUiStyle.Role.Title, 25, Vector2.zero, new Vector2(240, 36));
        SavePrefab(temp, Root + "/Prefabs/CompactTitle.prefab");
        var button = ActionButton(null, theme, "Acción", Vector2.zero).gameObject;
        SavePrefab(button, Root + "/Prefabs/CompactAction.prefab");
        var track = new GameObject("Barra compacta", typeof(RectTransform), typeof(Image));
        ((RectTransform)track.transform).sizeDelta = new Vector2(140, 7);
        var trackImage = track.GetComponent<Image>();
        trackImage.sprite = theme.solid;
        trackImage.color = new Color(7f / 255, 15f / 255, 23f / 255, .85f);
        trackImage.raycastTarget = false;
        var fillRect = Rect("Relleno", track.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(1, 1);
        fillRect.offsetMax = new Vector2(-1, -1);
        var fillImage = fillRect.gameObject.AddComponent<Image>();
        fillImage.sprite = theme.solid;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.raycastTarget = false;
        track.AddComponent<FangUiGauge>().Configure(theme, FangUiGauge.Kind.Health, fillImage);
        SavePrefab(track, Root + "/Prefabs/CompactGauge.prefab");
    }

    private static void AddPreviewGauges(FangUiTheme theme)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            Transform group = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Fang UI Foundation") group = root.transform.Find("Grupo · muestra");
            if (group == null || group.Find("Salud · muestra") != null) return;
            var rect = (RectTransform)group;
            rect.sizeDelta = new Vector2(350, 200);
            var magus = group.Find("Magus");
            if (magus != null) ((RectTransform)magus).anchoredPosition = new Vector2(20, -133);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/CompactGauge.prefab");
            var health = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            health.name = "Salud · muestra";
            health.transform.SetParent(group, false);
            var healthRect = (RectTransform)health.transform;
            healthRect.anchorMin = healthRect.anchorMax = new Vector2(0, 1);
            healthRect.pivot = new Vector2(0, 1);
            healthRect.anchoredPosition = new Vector2(20, -111);
            healthRect.sizeDelta = new Vector2(140, 7);
            health.GetComponent<FangUiGauge>().SetProgress(1);
            var mana = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            mana.name = "Maná · muestra";
            mana.transform.SetParent(group, false);
            var manaRect = (RectTransform)mana.transform;
            manaRect.anchorMin = manaRect.anchorMax = new Vector2(0, 1);
            manaRect.pivot = new Vector2(0, 1);
            manaRect.anchoredPosition = new Vector2(175, -111);
            manaRect.sizeDelta = new Vector2(140, 7);
            mana.GetComponent<FangUiGauge>().Configure(theme, FangUiGauge.Kind.Mana,
                mana.transform.Find("Relleno").GetComponent<Image>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    private static void SavePrefab(GameObject go, string path)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
    }

    private static void CreatePreviewScene(FangUiTheme theme)
    {
        if (!File.Exists(PreviewPath))
        {
            File.Copy("Docs/Design-HUD-combate/battle-background.png", PreviewPath);
            AssetDatabase.ImportAsset(PreviewPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PreviewPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 0, -10);
            camera.GetComponent<Camera>().orthographic = true;
            var canvasObject = new GameObject("Fang UI Foundation", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var bg = Rect("Referencia Entrance", canvasObject.transform, Vector2.zero, Vector2.zero,
                Vector2.zero, Vector2.zero);
            bg.anchorMin = Vector2.zero;
            bg.anchorMax = Vector2.one;
            bg.offsetMin = bg.offsetMax = Vector2.zero;
            var bgImage = bg.gameObject.AddComponent<Image>();
            bgImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PreviewPath);
            bgImage.raycastTarget = false;
            Transform canvasTransform = canvasObject.transform;
            var group = Surface(canvasTransform, "Grupo · muestra", theme, Vector2.zero, Vector2.zero,
                new Vector2(24, 24), new Vector2(350, 164)).transform;
            Label(group, "GRUPO", theme, FangUiStyle.Role.Caption, 14, new Vector2(20, -14), new Vector2(130, 20));
            Rule(group, theme, new Vector2(20, -39), 300);
            Label(group, "Link", theme, FangUiStyle.Role.Title, 23, new Vector2(20, -46), new Vector2(130, 32));
            Label(group, "HP  10/10    MP  8/12", theme, FangUiStyle.Role.Body, 17, new Vector2(20, -81), new Vector2(290, 25));
            Label(group, "Magus", theme, FangUiStyle.Role.Title, 20, new Vector2(20, -111), new Vector2(140, 30));
            var actions = Surface(canvasTransform, "Acciones · muestra", theme, Vector2.right, Vector2.right,
                new Vector2(-24, 24), new Vector2(244, 180)).transform;
            Label(actions, "ACCIONES", theme, FangUiStyle.Role.Caption, 14, new Vector2(18, -12), new Vector2(180, 22));
            Rule(actions, theme, new Vector2(18, -38), 205);
            ActionButton(actions, theme, "Atacar", new Vector2(12, -45));
            ActionButton(actions, theme, "Habilidades", new Vector2(12, -83));
            var dialogue = Surface(canvasTransform, "Diálogo · muestra", theme, Vector2.up, Vector2.up,
                new Vector2(24, -24), new Vector2(470, 125)).transform;
            Label(dialogue, "Guardia de entrada", theme, FangUiStyle.Role.Title, 24, new Vector2(20, -13), new Vector2(390, 36));
            Rule(dialogue, theme, new Vector2(20, -54), 410);
            Label(dialogue, "El corredor permanece cerrado.", theme, FangUiStyle.Role.Body, 19,
                new Vector2(20, -62), new Vector2(410, 36));
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(events, scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
