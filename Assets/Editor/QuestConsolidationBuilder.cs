using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Ink.UnityIntegration;

public static class QuestConsolidationBuilder
{
    private const string QuestId = "ruta_corredor_prueba";
    [MenuItem("Tools/Fang/Crear escena de consolidación de misiones")]
    public static void Create()
    {
        const string destination = "Assets/Scenes/QuestConsolidationTest.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(destination) != null)
        { Debug.LogWarning("La escena de consolidación ya existe."); return; }
        const string storyPath = "Assets/Sources/Dialogue/ExploradoraCorredorPrueba.ink";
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
        if (ink == null || !ink.isCompiled) { Debug.LogError("El diálogo de la exploradora no está compilado."); return; }
        const string rewardPath = "Assets/Resources/Quests/InsigniaCorredor.asset";
        var reward = AssetDatabase.LoadAssetAtPath<WorldItemDefinition>(rewardPath);
        if (reward == null)
        {
            reward = ScriptableObject.CreateInstance<WorldItemDefinition>();
            reward.itemId = "insignia_corredor";
            reward.displayName = "Insignia del corredor";
            reward.description = "Una insignia recibida por completar la exploración del corredor.";
            AssetDatabase.CreateAsset(reward, rewardPath);
        }
        const string questPath = "Assets/Resources/Quests/RutaCorredorPrueba.asset";
        if (AssetDatabase.LoadAssetAtPath<QuestDefinition>(questPath) == null)
        {
            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.questId = QuestId;
            quest.displayName = "Ruta del corredor";
            quest.description = "Comprueba la placa, derrota a Magus y alcanza la zona marcada para recibir una insignia.";
            quest.objectives = new[] {
                new QuestObjective { type = QuestObjectiveType.SolvePuzzle, targetId = "placa_corredor",
                    description = "Activa la placa de presión." },
                new QuestObjective { type = QuestObjectiveType.Defeat, targetId = "Entrance/Magus",
                    description = "Derrota a Magus." },
                new QuestObjective { type = QuestObjectiveType.Reach, targetId = "meta_corredor",
                    description = "Llega a la zona marcada." }
            };
            quest.itemRewards = new[] { new QuestItemReward { item = reward, amount = 1 } };
            quest.completionFlags = new[] { "ruta_corredor_prueba_completa" };
            AssetDatabase.CreateAsset(quest, questPath);
        }
        AssetDatabase.SaveAssets();
        if (!AssetDatabase.CopyAsset("Assets/Scenes/QuestTest.unity", destination)) return;
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.OpenScene(destination, OpenSceneMode.Additive);
        try
        {
            TestSceneNavMesh.AssignEntrance(scene);
            BaseCharacter player = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var c in root.GetComponentsInChildren<BaseCharacter>(true))
                    if (c.characterData != null && c.characterData.characterType == CharacterType.Player) player = c;
            }
            if (player == null) throw new InvalidOperationException("Falta el jugador.");
            CreateTestPlate(scene, player);

            var giver = new GameObject("Exploradora de pruebas");
            SceneManager.MoveGameObjectToScene(giver, scene);
            giver.layer = LayerMask.NameToLayer("Interactable");
            giver.transform.position = player.transform.position + new Vector3(2.5f, .7f, 0);
            var renderer = giver.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sources/Dialogue/GuardiaPrueba.png");
            renderer.color = new Color(.65f, .85f, 1f);
            renderer.sortingOrder = 10;
            var collider = giver.AddComponent<BoxCollider2D>();
            collider.isTrigger = true; collider.size = new Vector2(.65f, 1.2f);
            var dialogue = giver.AddComponent<DialogueInteractable>();
            var dialogueData = new SerializedObject(dialogue);
            dialogueData.FindProperty("speakerName").stringValue = "Exploradora";
            dialogueData.FindProperty("story").objectReferenceValue = ink;
            dialogueData.ApplyModifiedPropertiesWithoutUndo();

            var area = new GameObject("Meta de la misión");
            SceneManager.MoveGameObjectToScene(area, scene);
            area.transform.position = player.transform.position + new Vector3(2f, -2.5f, 0);
            var trigger = area.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true; trigger.size = new Vector2(1.2f, 1.2f);
            var areaComponent = area.AddComponent<QuestArea>();
            var areaData = new SerializedObject(areaComponent);
            areaData.FindProperty("areaId").stringValue = "meta_corredor";
            areaData.ApplyModifiedPropertiesWithoutUndo();
            var marker = new GameObject("Marcador");
            marker.transform.SetParent(area.transform, false);
            var markerRenderer = marker.AddComponent<SpriteRenderer>();
            markerRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sources/Dialogue/LlavePrueba.png");
            markerRenderer.color = Color.cyan;
            markerRenderer.sortingOrder = 9;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("QuestConsolidationTest creada. Meta: " + area.transform.position);
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(destination);
    }

    private static void CreateTestPlate(Scene scene, BaseCharacter player)
    {
        const string path = "Assets/Sources/Dialogue/PlacaMisionPrueba.png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            var texture = new Texture2D(32, 16, TextureFormat.RGBA32, false);
            var pixels = new Color[32 * 16];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 32; x++)
                    if (x >= 1 && x <= 30 && y >= 1 && y <= 14)
                        pixels[y * 32 + x] = x < 4 || x > 27 || y < 4 || y > 11
                            ? new Color(.18f, .25f, .3f) : new Color(.25f, .72f, .73f);
            texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 32;
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        var go = new GameObject("Placa de misión");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = player.transform.position + new Vector3(0, 2.4f, 0);
        var visual = go.AddComponent<SpriteRenderer>();
        visual.sprite = sprite; visual.sortingOrder = 2;
        var plate = go.AddComponent<PressurePlate>();
        var plateData = new SerializedObject(plate);
        plateData.FindProperty("signalId").stringValue = "quest_placa_corredor";
        plateData.FindProperty("detectionMask").intValue = LayerMask.GetMask("Default", "Obstacles");
        plateData.FindProperty("detectionSize").vector2Value = new Vector2(1f, .5f);
        plateData.FindProperty("visual").objectReferenceValue = visual;
        plateData.ApplyModifiedPropertiesWithoutUndo();
        var completion = go.AddComponent<QuestPuzzleCompletion>();
        var data = new SerializedObject(completion);
        data.FindProperty("signalId").stringValue = "quest_placa_corredor";
        data.FindProperty("puzzleId").stringValue = "placa_corredor";
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Tools/Fang/Reparar placa de consolidación")]
    public static void RepairPlate()
    {
        if (Application.isPlaying) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/QuestConsolidationTest.unity", OpenSceneMode.Additive);
        try
        {
            BaseCharacter player = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var old in root.GetComponentsInChildren<QuestPuzzleCompletion>(true))
                    UnityEngine.Object.DestroyImmediate(old);
                foreach (var c in root.GetComponentsInChildren<BaseCharacter>(true))
                    if (c.characterData != null && c.characterData.characterType == CharacterType.Player) player = c;
            }
            if (player == null) throw new InvalidOperationException("Falta el jugador.");
            CreateTestPlate(scene, player);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [MenuItem("Tools/Fang/Validar consolidación de misiones")]
    public static void Validate()
    {
        if (Application.isPlaying) return;
        void Reset()
        {
            NarrativeProgress.ResetSession(); ExplorationInventory.ResetSession(); QuestJournal.ResetSession();
        }
        Reset();
        try
        {
            var quest = QuestJournal.Find(QuestId);
            var reward = AssetDatabase.LoadAssetAtPath<WorldItemDefinition>("Assets/Resources/Quests/InsigniaCorredor.asset");
            if (quest == null || reward == null) throw new Exception("Faltan los datos de prueba.");
            NarrativeProgress.StartQuest(QuestId);
            if (QuestJournal.Tracked != QuestId) throw new Exception("Seguimiento incorrecto.");
            QuestJournal.ReportEvent(QuestObjectiveType.SolvePuzzle, "placa_corredor", "placa_corredor");
            QuestJournal.ReportEvent(QuestObjectiveType.SolvePuzzle, "placa_corredor", "placa_corredor");
            if (QuestJournal.Stage(QuestId) != 1) throw new Exception("Puzle incorrecto.");
            QuestJournal.ReportEvent(QuestObjectiveType.Defeat, "Entrance/Magus", "Entrance/Magus");
            if (QuestJournal.Stage(QuestId) != 2) throw new Exception("Derrota incorrecta.");
            QuestJournal.ReportEvent(QuestObjectiveType.Reach, "meta_corredor", "meta_corredor");
            NarrativeProgress.CompleteQuest(QuestId);
            if (NarrativeProgress.GetQuest(QuestId) != NarrativeProgress.QuestStatus.Completed ||
                ExplorationInventory.Count(reward.itemId) != 1 || !NarrativeProgress.HasFlag("ruta_corredor_prueba_completa"))
                throw new Exception("Recompensa o finalización incorrecta.");
            Debug.Log("Consolidación validada: seguimiento, puzle, derrota, zona y recompensa única.");
        }
        finally { Reset(); }
    }
}
