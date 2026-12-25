using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PositioningTestSceneBuilder
{
    [MenuItem("Tools/Battle/Create Positioning Test Scene")]
    public static void Create()
    {
        const string path = "Assets/Scenes/BattlePositioningTest.unity";
        if (File.Exists(path)) { Debug.LogWarning("La escena de prueba ya existe."); return; }
        AssetDatabase.CopyAsset("Assets/Scenes/Entrance.unity", path);
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            BaseCharacter player = null, enemy = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Link") player = root.GetComponent<BaseCharacter>();
                else if (root.name == "Magus") enemy = root.GetComponent<BaseCharacter>();
                else if (root.name != "==CAMERAS==" && root.name != "==MANAGERS==" &&
                         root.name != "PlayerSpawn" && root.name != "Confiner" &&
                         root.name != "EventSystem" && root.name != "UIFade") Object.DestroyImmediate(root);
            }
            if (player == null || enemy == null) throw new System.Exception("Faltan Link o Magus en Entrance.");
            var texture = new Texture2D(2, 2);
            texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            texture.Apply();
            const string image = "Assets/Scenes/PositioningTestTile.png";
            File.WriteAllBytes(image, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(image);
            var importer = (TextureImporter)AssetImporter.GetAtPath(image);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 2;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(image);

            var areas = new List<Rect> {
                new Rect(-7,-1.5f,14,3), new Rect(22.5f,-7,3,14),
                new Rect(41,-2,8,3), new Rect(46,1,3,5),
                new Rect(64,-3,6,6), new Rect(70,-1,4,2), new Rect(74,-3,6,6),
                new Rect(93,-2.5f,6,5)
            };
            var layout = new GameObject("Zonas de prueba");
            foreach (Rect r in areas)
                Tile(layout.transform, sprite, r.center, r.size, new Color(.18f,.29f,.32f), false);
            // Bordes exteriores de la unión de las áreas, en celdas de medio punto.
            var cells = new HashSet<Vector2Int>();
            foreach (Rect r in areas)
                for (int x = Mathf.RoundToInt(r.xMin*2); x < Mathf.RoundToInt(r.xMax*2); x++)
                for (int y = Mathf.RoundToInt(r.yMin*2); y < Mathf.RoundToInt(r.yMax*2); y++)
                    cells.Add(new Vector2Int(x,y));
            foreach (var cell in cells)
            foreach (var dir in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
            {
                if (cells.Contains(cell + dir)) continue;
                Vector2 pos = new Vector2(cell.x*.5f+.25f, cell.y*.5f+.25f) + (Vector2)dir * .4f;
                Vector2 size = dir.x != 0 ? new Vector2(.3f,.5f) : new Vector2(.5f,.3f);
                Tile(layout.transform, sprite, pos, size, new Color(.47f,.56f,.59f), true);
            }
            var nav = new GameObject("Navegación de prueba").AddComponent<PositioningTestNavigation>();
            nav.floorAreas = areas.ToArray();
            var stations = new GameObject("Estaciones").AddComponent<PositioningTestStations>();
            stations.enemy = enemy;
            stations.playerStarts = new[] { new Vector2(-5,0), new Vector2(24,-5), new Vector2(42,-.5f), new Vector2(65,0), new Vector2(94,0) };
            stations.enemyStarts = new[] { new Vector2(4,0), new Vector2(24,4), new Vector2(47.5f,4), new Vector2(78,0), new Vector2(98,0) };
            stations.stationNames = new[] { "1 · Pasillo horizontal", "2 · Pasillo vertical", "3 · Esquina", "4 · Puerta", "5 · Habitación" };
            player.transform.position = new Vector3(-5,0,player.transform.position.z);
            enemy.transform.position = new Vector3(4,0,enemy.transform.position.z);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != "Confiner") continue;
                foreach (var poly in root.GetComponentsInChildren<PolygonCollider2D>(true))
                {
                    poly.pathCount = 1;
                    poly.SetPath(0, new[] { new Vector2(-20,-25), new Vector2(115,-25), new Vector2(115,25), new Vector2(-20,25) });
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
        AssetDatabase.Refresh();
    }

    private static void Tile(Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color color, bool wall)
    {
        var go = new GameObject(wall ? "Límite" : "Suelo");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x,pos.y,wall ? -.1f : 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = wall ? -1 : -10;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = size;
        if (wall)
        {
            go.layer = 6;
            go.AddComponent<BoxCollider2D>().size = size;
        }
    }
}
