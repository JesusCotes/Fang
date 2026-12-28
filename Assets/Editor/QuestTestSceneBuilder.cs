using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class QuestTestSceneBuilder
{
    [MenuItem("Tools/Fang/Validar misión de prueba")]
    public static void ValidateQuest()
    {
        if (Application.isPlaying) { Debug.LogWarning("Detén Play antes de validar."); return; }
        var key = AssetDatabase.LoadAssetAtPath<WorldItemDefinition>("Assets/Resources/Quests/LlaveGuardia.asset");
        if (key == null) { Debug.LogError("Falta la llave de prueba."); return; }
        void Reset()
        {
            NarrativeProgress.ResetSession();
            ExplorationInventory.ResetSession();
            QuestJournal.ResetSession();
        }
        Reset();
        try
        {
            NarrativeProgress.StartQuest("mensaje_guardia");
            bool started = QuestJournal.Stage("mensaje_guardia") == 0;
            ExplorationInventory.Add(key);
            bool collected = QuestJournal.Stage("mensaje_guardia") == 1;
            NarrativeProgress.SetFlag("door:puerta_guardia");
            QuestJournal.Report(QuestObjectiveType.Unlock, "puerta_guardia");
            bool unlocked = QuestJournal.Stage("mensaje_guardia") == 2;
            QuestJournal.Report(QuestObjectiveType.Talk, "guardia");
            bool completed = NarrativeProgress.GetQuest("mensaje_guardia") == NarrativeProgress.QuestStatus.Completed;
            if (started && collected && unlocked && completed)
                Debug.Log("Misión validada: inicio, llave, puerta y conversación.");
            else Debug.LogError("Falló la progresión de la misión de prueba.");
        }
        finally { Reset(); }
    }

    [MenuItem("Tools/Fang/Crear escena de misiones de prueba")]
    public static void Create()
    {
        const string source = "Assets/Scenes/DialogueTest.unity";
        const string folder = "Assets/Resources/Quests";
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory("Assets/Sources/Dialogue");
        AssetDatabase.Refresh();
        const string keyPath = folder + "/LlaveGuardia.asset";
        var key = AssetDatabase.LoadAssetAtPath<WorldItemDefinition>(keyPath);
        if (key == null)
        {
            key = ScriptableObject.CreateInstance<WorldItemDefinition>();
            key.itemId = "llave_guardia";
            key.displayName = "Llave del guardia";
            key.description = "Una llave de bronce que abre la puerta del corredor.";
            AssetDatabase.CreateAsset(key, keyPath);
        }
        const string questPath = folder + "/MensajeGuardia.asset";
        if (AssetDatabase.LoadAssetAtPath<QuestDefinition>(questPath) == null)
        {
            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.questId = "mensaje_guardia";
            quest.displayName = "La puerta del guardia";
            quest.description = "El guardia necesita que abras el paso al corredor. Busca su llave y vuelve a hablar con él.";
            quest.objectives = new[] {
                new QuestObjective { type = QuestObjectiveType.Collect, targetId = key.itemId,
                    description = "Encuentra la llave del guardia." },
                new QuestObjective { type = QuestObjectiveType.Unlock, targetId = "puerta_guardia",
                    description = "Abre la puerta del corredor con la llave." },
                new QuestObjective { type = QuestObjectiveType.Talk, targetId = "guardia",
                    description = "Regresa con el guardia." }
            };
            AssetDatabase.CreateAsset(quest, questPath);
        }
        Sprite keySprite = MakeSprite("Assets/Sources/Dialogue/LlavePrueba.png", false);
        Sprite doorSprite = MakeSprite("Assets/Sources/Dialogue/PuertaPrueba.png", true);
        AssetDatabase.SaveAssets();
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(source) == null)
        { Debug.LogError("Falta DialogueTest."); return; }
        const string destination = "Assets/Scenes/QuestTest.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(destination) != null)
        { Debug.LogWarning("QuestTest ya existe. Se conservará la escena actual."); return; }
        if (!AssetDatabase.CopyAsset(source, destination)) return;
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.OpenScene(destination, OpenSceneMode.Additive);
        try
        {
            TestSceneNavMesh.AssignEntrance(scene);
            BaseCharacter player = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var c in root.GetComponentsInChildren<BaseCharacter>(true))
                    if (c.characterData != null && c.characterData.characterType == CharacterType.Player) player = c;
            if (player == null) { Debug.LogError("No se encontró al jugador."); return; }
            int interact = LayerMask.NameToLayer("Interactable");
            int obstacle = LayerMask.NameToLayer("Obstacles");
            var pickup = new GameObject("Llave del guardia");
            SceneManager.MoveGameObjectToScene(pickup, scene);
            pickup.layer = interact;
            pickup.transform.position = player.transform.position + new Vector3(-1.4f, .7f, 0);
            var keyRenderer = pickup.AddComponent<SpriteRenderer>();
            keyRenderer.sprite = keySprite; keyRenderer.sortingOrder = 10;
            var pickupCollider = pickup.AddComponent<BoxCollider2D>();
            pickupCollider.isTrigger = true; pickupCollider.size = new Vector2(.8f, .8f);
            var pickupComponent = pickup.AddComponent<WorldItemPickup>();
            var pickupData = new SerializedObject(pickupComponent);
            pickupData.FindProperty("pickupId").stringValue = "llave_entrada";
            pickupData.FindProperty("item").objectReferenceValue = key;
            pickupData.ApplyModifiedPropertiesWithoutUndo();

            var doorObject = new GameObject("Puerta del guardia");
            SceneManager.MoveGameObjectToScene(doorObject, scene);
            doorObject.layer = obstacle;
            doorObject.transform.position = player.transform.position + new Vector3(0, -2f, 0);
            var blocking = doorObject.AddComponent<BoxCollider2D>();
            blocking.size = new Vector2(.9f, 1.4f);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(doorObject.transform, false);
            var doorRenderer = visual.AddComponent<SpriteRenderer>();
            doorRenderer.sprite = doorSprite; doorRenderer.sortingOrder = 10;
            var door = doorObject.AddComponent<Door>();
            var doorData = new SerializedObject(door);
            doorData.FindProperty("keyControlled").boolValue = true;
            doorData.FindProperty("blockingCollider").objectReferenceValue = blocking;
            doorData.FindProperty("visual").objectReferenceValue = visual.transform;
            doorData.ApplyModifiedPropertiesWithoutUndo();
            var keyDoor = doorObject.AddComponent<KeyDoorInteractable>();
            var doorKeyData = new SerializedObject(keyDoor);
            doorKeyData.FindProperty("doorId").stringValue = "puerta_guardia";
            doorKeyData.FindProperty("key").objectReferenceValue = key;
            doorKeyData.FindProperty("door").objectReferenceValue = door;
            doorKeyData.ApplyModifiedPropertiesWithoutUndo();
            var trigger = new GameObject("Interacción");
            trigger.layer = interact;
            trigger.transform.SetParent(doorObject.transform, false);
            var triggerCollider = trigger.AddComponent<BoxCollider2D>();
            triggerCollider.isTrigger = true; triggerCollider.size = new Vector2(1f, 1.4f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("QuestTest creada con llave y puerta.");
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(destination);
    }

    private static Sprite MakeSprite(string path, bool door)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;
        int w = 32, h = door ? 48 : 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool visible = door ? x >= 2 && x < 30 && y >= 2 && y < 46 :
                    ((x - 10) * (x - 10) + (y - 19) * (y - 19) is >= 12 and <= 40) ||
                    (x >= 12 && x <= 26 && y >= 12 && y <= 17) ||
                    (x >= 22 && x <= 26 && y >= 8 && y <= 14);
                if (!visible) continue;
                pixels[y * w + x] = door
                    ? (x < 5 || x > 26 || y < 5 || y > 42 ? new Color(.25f, .15f, .08f)
                        : x % 7 < 2 ? new Color(.38f, .23f, .12f) : new Color(.57f, .35f, .18f))
                    : new Color(.95f, .73f, .25f);
            }
        tex.SetPixels(pixels); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = 32;
        importer.filterMode = FilterMode.Point;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
