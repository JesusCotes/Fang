using System;
using System.Collections.Generic;
using Ink.UnityIntegration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Integración de la misión en las escenas de juego. Se ejecuta una sola vez.
public static class IntegrarRutaCorredor
{
    private const string GroupName = "Ruta del corredor";
    private const string QuestPath = "Assets/Resources/Quests/RutaCorredor.asset";

    [MenuItem("Tools/Fang/Integrar ruta del corredor en escenas reales")]
    public static void Integrar()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Detén Play antes de integrar.");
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
                if (scene.isDirty) throw new InvalidOperationException("Guarda o descarta los cambios pendientes de " + name);
                foreach (var root in scene.GetRootGameObjects())
                    if (root.name == GroupName)
                        throw new InvalidOperationException("La ruta ya existe en " + name + ". No se duplicará.");
                scenes.Add(name, scene);
            }
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(QuestPath);
            var key = AssetDatabase.LoadAssetAtPath<WorldItemDefinition>("Assets/Resources/Quests/LlaveGuardia.asset");
            var ink = AssetDatabase.LoadAssetAtPath<InkFile>("Assets/Sources/Dialogue/ExploradoraCorredor.ink");
            var npcSprite = SpriteAt("GuardiaPrueba");
            var keySprite = SpriteAt("LlavePrueba");
            var markerSprite = SpriteAt("PlacaMisionPrueba");
            var gate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Puzzles/Gate.prefab");
            var plate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Puzzles/PressurePlate.prefab");
            var magus = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Magus.prefab");
            var eco = AssetDatabase.LoadAssetAtPath<CharacterData>("Assets/ScriptableObjects/BattlePhase6/EcoPhase6.asset");
            if (quest == null || key == null || ink == null || !ink.isCompiled || npcSprite == null ||
                keySprite == null || markerSprite == null || gate == null || plate == null || magus == null || eco == null)
                throw new InvalidOperationException("Faltan recursos o el diálogo Ink todavía no está compilado.");
            var entrance = scenes["Entrance"];
            GameObject sourceBox = null, oldMagus = null;
            foreach (var root in entrance.GetRootGameObjects())
            {
                if (root.name == "Caja" && root.GetComponent<PushableObject>() != null) sourceBox = root;
                if (root.name == "Magus" && root.GetComponent<BaseCharacter>() != null) oldMagus = root;
            }
            if (sourceBox == null || oldMagus == null) throw new InvalidOperationException("Faltan la caja o Magus originales.");
            AreaExit entranceExit = ExitTo(entrance, "Corridors");
            AreaExit corridorExit = ExitTo(scenes["Corridors"], "Throne");
            AreaExit throneExit = ExitTo(scenes["Throne"], "Room");

            var groups = new Dictionary<string, Transform>();
            foreach (var pair in scenes)
                groups.Add(pair.Key, NewObject(GroupName, pair.Value, null, Vector3.zero).transform);

            var npc = NewObject("Exploradora", entrance, groups["Entrance"], new Vector3(-8.3f, -2.4f, 0));
            npc.layer = LayerMask.NameToLayer("Interactable");
            AddSprite(npc, npcSprite, 10);
            var npcCollider = npc.AddComponent<BoxCollider2D>();
            npcCollider.isTrigger = true; npcCollider.size = new Vector2(.8f, 1.25f);
            var dialogue = npc.AddComponent<DialogueInteractable>();
            Set(dialogue, "speakerName", "Exploradora");
            Set(dialogue, "story", ink);

            var pickup = NewObject("Llave del guardia", entrance, groups["Entrance"], new Vector3(-10.2f, -2.3f, 0));
            pickup.layer = LayerMask.NameToLayer("Interactable");
            AddSprite(pickup, keySprite, 10);
            var pickupCollider = pickup.AddComponent<BoxCollider2D>();
            pickupCollider.isTrigger = true; pickupCollider.size = new Vector2(.8f, .8f);
            var item = pickup.AddComponent<WorldItemPickup>();
            Set(item, "pickupId", "ruta_llave_entrada"); Set(item, "item", key);

            var keyGate = Spawn(gate, entrance, groups["Entrance"], "Puerta de la entrada", new Vector3(-5.5f, 25.2f, 0));
            var keyDoor = keyGate.GetComponent<Door>();
            Set(keyDoor, "keyControlled", true);
            var unlock = keyGate.AddComponent<KeyDoorInteractable>();
            Set(unlock, "doorId", "puerta_guardia"); Set(unlock, "key", key); Set(unlock, "door", keyDoor);
            var interaction = NewObject("Interacción", entrance, keyGate.transform, keyGate.transform.position);
            interaction.layer = LayerMask.NameToLayer("Interactable");
            var interactionCollider = interaction.AddComponent<BoxCollider2D>();
            interactionCollider.isTrigger = true; interactionCollider.size = new Vector2(3f, 2f);
            Set(entranceExit, "requiredFlag", "door:puerta_guardia");
            Set(entranceExit, "lockedMessage", "Necesitas la llave del guardia para abrir el paso.");

            var corridors = scenes["Corridors"];
            var box = UnityEngine.Object.Instantiate(sourceBox);
            SceneManager.MoveGameObjectToScene(box, corridors);
            box.name = "Caja de la placa";
            box.transform.SetParent(groups["Corridors"], true);
            box.transform.position = new Vector3(-12f, 21f, 0);
            box.SetActive(true);
            var pressure = Spawn(plate, corridors, groups["Corridors"], "Placa del corredor", new Vector3(-9f, 21f, 0));
            var pressureComponent = pressure.GetComponent<PressurePlate>();
            Set(pressureComponent, "signalId", "ruta_corredor_placa");
            Set(pressureComponent, "acceptsCharacters", false);
            var puzzle = pressure.AddComponent<QuestPuzzleCompletion>();
            Set(puzzle, "signalId", "ruta_corredor_placa"); Set(puzzle, "puzzleId", "placa_corredor");
            var gateObject = Spawn(gate, corridors, groups["Corridors"], "Rejas del corredor", new Vector3(-5.5f, 24.5f, 0));
            var gateDoor = gateObject.GetComponent<Door>();
            Set(gateDoor, "signalId", "ruta_corredor_placa"); Set(gateDoor, "openOnce", true);
            Set(corridorExit, "requiredFlag", "puzzle:placa_corredor");
            Set(corridorExit, "lockedMessage", "Coloca la caja sobre la placa del corredor.");

            var sentinel = Spawn(magus, corridors, groups["Corridors"], "Eco del corredor", new Vector3(-1f, 21f, 0));
            sentinel.GetComponent<BaseCharacter>().characterData = eco;
            foreach (var sprite in sentinel.GetComponentsInChildren<SpriteRenderer>(true))
                sprite.color = new Color(.65f, .85f, 1f, 1f);
            Set(sentinel.GetComponent<EnemyCombatTrigger>(), "encounterId", "Corridors/eco");
            Set(sentinel.GetComponent<EnemyCombatTrigger>(), "questTargetId", "");
            oldMagus.SetActive(false);
            var boss = Spawn(magus, scenes["Throne"], groups["Throne"], "Magus", new Vector3(-6f, 10.5f, 0));
            Set(boss.GetComponent<EnemyCombatTrigger>(), "encounterId", "Throne/Magus");
            Set(boss.GetComponent<EnemyCombatTrigger>(), "questTargetId", "");
            Set(throneExit, "requiredQuestId", "ruta_corredor");
            Set(throneExit, "requiredQuestStage", 5);
            Set(throneExit, "lockedMessage", "Completa la ruta y derrota a Magus antes de entrar.");

            var goal = NewObject("Meta de la ruta", scenes["Room"], groups["Room"], new Vector3(-5.5f, 1.5f, 0));
            var goalCollider = goal.AddComponent<BoxCollider2D>();
            goalCollider.isTrigger = true; goalCollider.size = new Vector2(1.5f, 1.5f);
            var goalArea = goal.AddComponent<QuestArea>();
            Set(goalArea, "areaId", "meta_corredor");
            AddSprite(goal, markerSprite, 3).color = new Color(1f, .8f, .3f);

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
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar " + scene.name);
            }
            Debug.Log("Ruta del corredor integrada en Entrance, Corridors, Throne y Room.");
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
        AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sources/Dialogue/" + name + ".png");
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
        throw new InvalidOperationException("Falta la salida hacia " + destination + " en " + scene.name);
    }
    private static void Set(UnityEngine.Object target, string field, object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(field);
        if (property == null) throw new InvalidOperationException("Campo inexistente: " + field);
        if (value is bool b) property.boolValue = b;
        else if (value is int i) property.intValue = i;
        else if (value is string s) property.stringValue = s;
        else if (value is UnityEngine.Object obj) property.objectReferenceValue = obj;
        else throw new ArgumentException(field);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
