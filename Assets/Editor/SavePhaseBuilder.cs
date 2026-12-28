using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SavePhaseBuilder : IPreprocessBuildWithReport
{
    private const string CatalogPath = "Assets/Resources/Save/SaveCatalog.asset";
    private const string PrefabPath = "Assets/Prefabs/SaveCheckpoint.prefab";
    private const string SpritePath = "Assets/Resources/Save/CheckpointCrystal.png";
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report) => UpdateCatalog();

    [MenuItem("Tools/Fang/Guardado/Actualizar catálogo")]
    public static void UpdateCatalog()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Save"))
            AssetDatabase.CreateFolder("Assets/Resources", "Save");
        var catalog = AssetDatabase.LoadAssetAtPath<SaveCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<SaveCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
        catalog.entries.Clear();
        foreach (string type in new[] { "CharacterData", "BattleItem", "WorldItemDefinition", "Prefab" })
        foreach (string guid in AssetDatabase.FindAssets("t:" + type, new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (type == "Prefab" && (!(asset is GameObject go) || go.GetComponent<BaseCharacter>() == null)) continue;
            if (asset != null) catalog.entries.Add(new SaveCatalogEntry { id = guid, asset = asset });
        }
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log("Catálogo de guardado actualizado: " + catalog.entries.Count + " referencias.");
    }

    [MenuItem("Tools/Fang/Guardado/Crear punto de guardado")]
    public static GameObject CreateCheckpoint()
    {
        UpdateCatalog();
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null) return existing;
        if (!File.Exists(SpritePath))
        {
            var tex = new Texture2D(24, 32, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 24; x++)
            {
                float dx = Mathf.Abs(x - 11.5f);
                bool baseShape = y >= 2 && y <= 5 && dx <= (y == 2 ? 10 : 8);
                float width = y < 16 ? (y - 5) * .7f : (31 - y) * .7f;
                bool crystal = y >= 6 && y <= 30 && dx <= width;
                Color color = baseShape ? new Color(.24f, .28f, .35f) :
                    crystal ? (x < 11 ? new Color(.32f, .92f, .96f) : new Color(.08f, .51f, .69f)) : Color.clear;
                if (crystal && dx > width - 1) color = new Color(.08f, .27f, .4f);
                tex.SetPixel(x, y, color);
            }
            tex.Apply();
            File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SpritePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 24;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        var obj = new GameObject("SaveCheckpoint");
        obj.layer = LayerMask.NameToLayer("Interactable");
        var sprite = obj.AddComponent<SpriteRenderer>();
        sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        sprite.sortingOrder = 10;
        var collider = obj.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.offset = new Vector2(0, .65f);
        collider.size = new Vector2(.8f, 1.2f);
        obj.AddComponent<SaveCheckpoint>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(obj, PrefabPath);
        UnityEngine.Object.DestroyImmediate(obj);
        return prefab;
    }

    [MenuItem("Tools/Fang/Guardado/Crear escena de prueba")]
    public static void CreateTestScene()
    {
        const string destination = "Assets/Scenes/SaveCheckpointTest.unity";
        var prefab = CreateCheckpoint();
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(destination) != null)
        { Debug.LogWarning("La escena de guardado ya existe."); return; }
        if (!AssetDatabase.CopyAsset("Assets/Scenes/QuestConsolidationTest.unity", destination)) return;
        var scene = EditorSceneManager.OpenScene(destination, OpenSceneMode.Additive);
        try
        {
            TestSceneNavMesh.AssignEntrance(scene);
            BaseCharacter player = null;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var c in root.GetComponentsInChildren<BaseCharacter>(true))
                if (c.characterData != null && c.characterData.characterType == CharacterType.Player) player = c;
            if (player == null) throw new InvalidOperationException("Falta Link en la escena de prueba.");
            var checkpoint = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            checkpoint.transform.position = player.transform.position + new Vector3(0, 1.7f, 0);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
        AssetDatabase.SaveAssets();
        Debug.Log("Escena de prueba de guardado creada.");
    }
}
