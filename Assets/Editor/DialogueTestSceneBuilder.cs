using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Ink.UnityIntegration;

public static class DialogueTestSceneBuilder
{
    [MenuItem("Tools/Fang/Validar diálogo de prueba")]
    public static void ValidateStory()
    {
        var ink = AssetDatabase.LoadAssetAtPath<InkFile>("Assets/Sources/Dialogue/GuardiaEntrada.ink");
        if (ink == null || !ink.isCompiled) { Debug.LogError("Ink no está compilado."); return; }
        bool flagged = false;
        Ink.Runtime.Story MakeStory()
        {
            var result = new Ink.Runtime.Story(ink.storyJson);
            result.BindExternalFunction<string>("has_flag", id => flagged && id == "guardia_avisado", true);
            return result;
        }
        var story = MakeStory();
        while (story.canContinue) story.Continue();
        if (story.currentChoices.Count != 3) { Debug.LogError("Se esperaban tres opciones."); return; }
        story.ChooseChoiceIndex(0);
        bool flagTag = false, questTag = false;
        while (story.canContinue)
        {
            story.Continue();
            foreach (string tag in story.currentTags)
            {
                flagTag |= tag.Trim() == "flag:guardia_avisado";
                questTag |= tag.Trim() == "quest:start:mensaje_guardia";
            }
        }
        flagged = flagTag;
        var revisit = MakeStory();
        string text = "";
        while (revisit.canContinue) text += revisit.Continue();
        if (flagTag && questTag && revisit.currentChoices.Count == 0 && text.Contains("Busca la llave"))
            Debug.Log("Validación de diálogo correcta: opciones, etiquetas y condición.");
        else Debug.LogError("Falló la validación de las etiquetas o la condición.");
    }

    [MenuItem("Tools/Fang/Crear escena de diálogo de prueba")]
    public static void Create()
    {
        const string source = "Assets/Scenes/Entrance.unity";
        const string storyPath = "Assets/Sources/Dialogue/GuardiaEntrada.ink";
        const string spritePath = "Assets/Sources/Dialogue/GuardiaPrueba.png";
        AssetDatabase.Refresh();
        var ink = AssetDatabase.LoadAssetAtPath<InkFile>(storyPath);
        if (ink != null && !ink.isCompiled)
        {
            var importer = AssetImporter.GetAtPath(storyPath);
            var settings = new SerializedObject(importer);
            var master = settings.FindProperty("compileAsMasterFileOverride");
            if (master != null)
            {
                master.boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
                importer.SaveAndReimport();
                ink = AssetDatabase.LoadAssetAtPath<InkFile>(storyPath);
            }
        }
        if (ink == null || !ink.isCompiled)
        {
            Debug.LogError("El archivo GuardiaEntrada.ink aún no está compilado. Revisa el importador de Ink.");
            return;
        }
        if (!AssetDatabase.LoadAssetAtPath<Sprite>(spritePath)) CreateGuardSprite(spritePath);
        string destination = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/DialogueTest.unity");
        if (!AssetDatabase.CopyAsset(source, destination)) return;
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.OpenScene(destination, OpenSceneMode.Additive);
        try
        {
            TestSceneNavMesh.AssignEntrance(scene);
            BaseCharacter player = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var character in root.GetComponentsInChildren<BaseCharacter>(true))
                    if (character.characterData != null && character.characterData.characterType == CharacterType.Player)
                        player = character;
            if (player == null)
            {
                Debug.LogError("No se encontró el jugador en la copia de Entrance.");
                return;
            }
            var guard = new GameObject("Guardia de diálogo");
            SceneManager.MoveGameObjectToScene(guard, scene);
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer >= 0) guard.layer = layer;
            else Debug.LogWarning("No existe la capa Interactable. Configura la capa del guardia y el detector.");
            // Posición inicial editable junto al jugador.
            guard.transform.position = player.transform.position + new Vector3(1.25f, .7f, 0);
            var sprite = guard.AddComponent<SpriteRenderer>();
            sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sprite.sortingOrder = 10;
            var collider = guard.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(.65f, 1.2f);
            var dialogue = guard.AddComponent<DialogueInteractable>();
            var serialized = new SerializedObject(dialogue);
            serialized.FindProperty("speakerName").stringValue = "Guardia";
            serialized.FindProperty("story").objectReferenceValue = ink;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Escena de prueba creada en " + destination);
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
        var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(destination);
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }

    private static void CreateGuardSprite(string path)
    {
        var texture = new Texture2D(32, 48, TextureFormat.RGBA32, false);
        var pixels = new Color[32 * 48];
        texture.SetPixels(pixels);
        void Fill(int x, int y, int width, int height, Color color)
        {
            for (int a = x; a < x + width; a++)
                for (int b = y; b < y + height; b++) texture.SetPixel(a, b, color);
        }
        Color outline = new Color(.12f, .13f, .19f);
        Color armor = new Color(.32f, .57f, .68f);
        Color gold = new Color(.91f, .72f, .33f);
        Fill(8, 2, 7, 10, outline); Fill(18, 2, 7, 10, outline);
        Fill(5, 10, 23, 20, outline); Fill(8, 12, 17, 17, armor);
        Fill(8, 15, 17, 3, gold); Fill(11, 23, 11, 3, gold);
        Fill(7, 29, 19, 15, outline); Fill(9, 31, 15, 11, armor);
        Fill(8, 32, 17, 3, gold); Fill(12, 36, 9, 3, outline);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = 32;
        importer.filterMode = FilterMode.Point;
        importer.SaveAndReimport();
    }
}
