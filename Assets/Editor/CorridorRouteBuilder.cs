using System;
using System.Collections.Generic;
using Ink.UnityIntegration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Builds the quest in the game scenes once.
public static class CorridorRouteBuilder
{
    private const string GroupName = "Ruta del corredor";
    private const string QuestPath = "Assets/Resources/Quests/RutaCorredor.asset";

    [MenuItem("Tools/Fang/Build Corridor Route in Game Scenes")]
    public static void BuildRoute()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode before building the route.");
        var previous = SceneManager.GetActiveScene();
        var scenes = new Dictionary<string, Scene>();
        var opened = new List<Scene>();
        try
        {
            foreach (string name in new[] { "Entrance", "Corridors", "Throne", "Room" })
            {
                string path = "Assets/Scenes/" + name + ".unity";
                var scene = SceneManager.GetSceneByPath(path);
                if (!scene.isLoaded)
                {
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    opened.Add(scene);
                }
                if (scene.isDirty) throw new InvalidOperationException("Save or discard pending changes in " + name);
                foreach (var root in scene.GetRootGameObjects())
                    if (root.name == GroupName)
                        throw new InvalidOperationException("The route already exists in " + name + ". It will not be duplicated.");
                scenes.Add(name, scene);
            }
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(QuestPath);
            var key = AssetDatabase.LoadAssetAtPath<WorldItemDefinition>("Assets/Resources/Quests/LlaveGuardia.asset");
            var ink = AssetDatabase.LoadAssetAtPath<InkFile>("Assets/Sources/Dialogue/ExploradoraCorredor.ink");
            var npcSprite = SpriteAt("Exploradora");
            var keySprite = SpriteAt("Llave");
            var markerSprite = SpriteAt("Marcador");
            var goalSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sources/Dialogue/PlacaMisionPrueba.png");
            var indicatorMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/UI/Icons/IndicadoresRuta.mat");
            var gate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Puzzles/Gate.prefab");
            var plate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Puzzles/PressurePlate.prefab");
            var magus = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Magus.prefab");
            var eco = AssetDatabase.LoadAssetAtPath<CharacterData>("Assets/ScriptableObjects/BattlePhase6/EcoPhase6.asset");
            if (quest == null || key == null || ink == null || !ink.isCompiled || npcSprite == null ||
                keySprite == null || markerSprite == null || goalSprite == null || indicatorMaterial == null ||
                gate == null || plate == null || magus == null || eco == null)
                throw new InvalidOperationException("Required assets are missing or the Ink dialogue has not been compiled.");
            var entrance = scenes["Entrance"];
            GameObject sourceBox = null, oldMagus = null;
            foreach (var root in entrance.GetRootGameObjects())
            {
                if (root.name == "Caja" && root.GetComponent<PushableObject>() != null) sourceBox = root;
                if (root.name == "Magus" && root.GetComponent<BaseCharacter>() != null) oldMagus = root;
            }
            if (sourceBox == null || oldMagus == null) throw new InvalidOperationException("The original box or Magus is missing.");
            AreaExit entranceExit = ExitTo(entrance, "Corridors");
            AreaExit corridorExit = ExitTo(scenes["Corridors"], "Throne");
            AreaExit throneExit = ExitTo(scenes["Throne"], "Room");

            var groups = new Dictionary<string, Transform>();
            foreach (var pair in scenes)
                groups.Add(pair.Key, NewObject(GroupName, pair.Value, null, Vector3.zero).transform);

            var npc = NewObject("Exploradora", entrance, groups["Entrance"], new Vector3(-8.3f, -2.4f, 0));
            npc.layer = LayerMask.NameToLayer("Interactable");
            AddSprite(npc, npcSprite, 10);
            var marker = NewObject("Indicador de misión", entrance, npc.transform, npc.transform.position);
            marker.transform.localPosition = new Vector3(0, 1.23f, 0);
            AddSprite(marker, markerSprite, 11).sharedMaterial = indicatorMaterial;
            var questMarker = marker.AddComponent<QuestGiverMarker>();
            SetSerializedField(questMarker, "questId", "ruta_corredor");
            var npcCollider = npc.AddComponent<BoxCollider2D>();
            npcCollider.isTrigger = true; npcCollider.size = new Vector2(.8f, 1.25f);
            var dialogue = npc.AddComponent<DialogueInteractable>();
            SetSerializedField(dialogue, "speakerName", "Exploradora");
            SetSerializedField(dialogue, "story", ink);

            var pickup = NewObject("Llave del guardia", entrance, groups["Entrance"], new Vector3(-10.2f, -2.3f, 0));
            pickup.layer = LayerMask.NameToLayer("Interactable");
            AddSprite(pickup, keySprite, 10).sharedMaterial = indicatorMaterial;
            var pickupCollider = pickup.AddComponent<BoxCollider2D>();
            pickupCollider.isTrigger = true; pickupCollider.size = new Vector2(.8f, .8f);
            var item = pickup.AddComponent<WorldItemPickup>();
            SetSerializedField(item, "pickupId", "ruta_llave_entrada"); SetSerializedField(item, "item", key);

            var keyGate = Spawn(gate, entrance, groups["Entrance"], "Puerta de la entrada", new Vector3(-5.5f, 25.2f, 0));
            var keyDoor = keyGate.GetComponent<Door>();
            SetSerializedField(keyDoor, "keyControlled", true);
            var unlock = keyGate.AddComponent<KeyDoorInteractable>();
            SetSerializedField(unlock, "doorId", "puerta_guardia"); SetSerializedField(unlock, "key", key); SetSerializedField(unlock, "door", keyDoor);
            var interaction = NewObject("Interacción", entrance, keyGate.transform, keyGate.transform.position);
            interaction.layer = LayerMask.NameToLayer("Interactable");
            var interactionCollider = interaction.AddComponent<BoxCollider2D>();
            interactionCollider.isTrigger = true; interactionCollider.size = new Vector2(3f, 2f);
            SetSerializedField(entranceExit, "requiredFlag", "door:puerta_guardia");
            SetSerializedField(entranceExit, "lockedMessage", "Necesitas la llave del guardia para abrir el paso.");

            var corridors = scenes["Corridors"];
            var box = UnityEngine.Object.Instantiate(sourceBox);
            SceneManager.MoveGameObjectToScene(box, corridors);
            box.name = "Caja de la placa";
            box.transform.SetParent(groups["Corridors"], true);
            box.transform.position = new Vector3(-12f, 21f, 0);
            box.SetActive(true);
            var pressure = Spawn(plate, corridors, groups["Corridors"], "Placa del corredor", new Vector3(-9f, 21f, 0));
            var pressureComponent = pressure.GetComponent<PressurePlate>();
            SetSerializedField(pressureComponent, "signalId", "ruta_corredor_placa");
            SetSerializedField(pressureComponent, "acceptsCharacters", false);
            var puzzle = pressure.AddComponent<QuestPuzzleCompletion>();
            SetSerializedField(puzzle, "signalId", "ruta_corredor_placa"); SetSerializedField(puzzle, "puzzleId", "placa_corredor");
            var gateObject = Spawn(gate, corridors, groups["Corridors"], "Rejas del corredor", new Vector3(-5.5f, 24.5f, 0));
            var gateDoor = gateObject.GetComponent<Door>();
            SetSerializedField(gateDoor, "signalId", "ruta_corredor_placa"); SetSerializedField(gateDoor, "openOnce", true);
            SetSerializedField(corridorExit, "requiredFlag", "puzzle:placa_corredor");
            SetSerializedField(corridorExit, "lockedMessage", "Coloca la caja sobre la placa del corredor.");

            var sentinel = Spawn(magus, corridors, groups["Corridors"], "Eco del corredor", new Vector3(-1f, 21f, 0));
            sentinel.GetComponent<BaseCharacter>().characterData = eco;
            foreach (var sprite in sentinel.GetComponentsInChildren<SpriteRenderer>(true))
                sprite.color = new Color(.65f, .85f, 1f, 1f);
            SetSerializedField(sentinel.GetComponent<EnemyCombatTrigger>(), "encounterId", "Corridors/eco");
            SetSerializedField(sentinel.GetComponent<EnemyCombatTrigger>(), "questTargetId", "");
            oldMagus.SetActive(false);
            var boss = Spawn(magus, scenes["Throne"], groups["Throne"], "Magus", new Vector3(-6f, 10.5f, 0));
            SetSerializedField(boss.GetComponent<EnemyCombatTrigger>(), "encounterId", "Throne/Magus");
            SetSerializedField(boss.GetComponent<EnemyCombatTrigger>(), "questTargetId", "");
            SetSerializedField(throneExit, "requiredQuestId", "ruta_corredor");
            SetSerializedField(throneExit, "requiredQuestStage", 5);
            SetSerializedField(throneExit, "lockedMessage", "Completa la ruta y derrota a Magus antes de entrar.");

            var goal = NewObject("Meta de la ruta", scenes["Room"], groups["Room"], new Vector3(-5.5f, 1.5f, 0));
            var goalCollider = goal.AddComponent<BoxCollider2D>();
            goalCollider.isTrigger = true; goalCollider.size = new Vector2(1.5f, 1.5f);
            var goalArea = goal.AddComponent<QuestArea>();
            SetSerializedField(goalArea, "areaId", "meta_corredor");
            AddSprite(goal, goalSprite, 3).color = new Color(1f, .8f, .3f);

            quest.displayName = "Ruta del corredor";
            quest.description = "Abre la entrada con la llave, resuelve la placa, derrota al eco y a Magus, y llega a la sala.";
            quest.objectives = new[] {
                Objective(QuestObjectiveType.Collect, "llave_guardia", "Recoge la llave del guardia en Entrance."),
                Objective(QuestObjectiveType.Unlock, "puerta_guardia", "Abre la puerta de la entrada."),
                Objective(QuestObjectiveType.SolvePuzzle, "placa_corredor", "Empuja la caja sobre la placa del corredor."),
                Objective(QuestObjectiveType.Defeat, "Corridors/eco", "Derrota al eco del corredor.", "combates_ruta"),
                Objective(QuestObjectiveType.Defeat, "Throne/Magus", "Derrota a Magus en el trono.", "combates_ruta"),
                Objective(QuestObjectiveType.Reach, "meta_corredor", "Llega a la marca de la sala.")
            };
            EditorUtility.SetDirty(quest);
            AssetDatabase.SaveAssets();
            foreach (var scene in scenes.Values)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save " + scene.name);
            }
            Debug.Log("Corridor route built in Entrance, Corridors, Throne and Room.");
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            foreach (var scene in opened) if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static QuestObjective Objective(QuestObjectiveType type, string id, string text, string group = null) =>
        new QuestObjective { type = type, targetId = id, description = text, parallelGroup = group };
    private static Sprite SpriteAt(string name) =>
        AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Icons/" + name + ".png");
    private static GameObject NewObject(string name, Scene scene, Transform parent, Vector3 position)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        if (parent != null) go.transform.SetParent(parent, true);
        go.transform.position = position;
        return go;
    }
    private static GameObject Spawn(GameObject prefab, Scene scene, Transform parent, string name, Vector3 position)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        go.name = name; go.transform.SetParent(parent, true); go.transform.position = position;
        return go;
    }
    private static SpriteRenderer AddSprite(GameObject go, Sprite sprite, int order)
    {
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite; renderer.sortingOrder = order;
        return renderer;
    }
    private static AreaExit ExitTo(Scene scene, string destination)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var exit in root.GetComponentsInChildren<AreaExit>(true))
                if (new SerializedObject(exit).FindProperty("sceneToLoad").stringValue == destination) return exit;
        throw new InvalidOperationException("Missing exit to " + destination + " en " + scene.name);
    }
    private static void SetSerializedField(UnityEngine.Object target, string field, object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(field);
        if (property == null) throw new InvalidOperationException("Missing field: " + field);
        if (value is bool b) property.boolValue = b;
        else if (value is int i) property.intValue = i;
        else if (value is string s) property.stringValue = s;
        else if (value is UnityEngine.Object obj) property.objectReferenceValue = obj;
        else throw new ArgumentException(field);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
