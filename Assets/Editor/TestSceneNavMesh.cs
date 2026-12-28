using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class TestSceneNavMesh
{
    public static void AssignEntrance(Scene scene)
    {
        var data = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Scenes/Entrance/NavMesh-NavMesh.asset");
        if (data == null) throw new System.InvalidOperationException("No se encontró el NavMesh de Entrance.");
        int assigned = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null || component.GetType().FullName != "NavMeshPlus.Components.NavMeshSurface") continue;
                var serialized = new SerializedObject(component);
                var property = serialized.FindProperty("m_NavMeshData");
                if (property == null) continue;
                property.objectReferenceValue = data;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(component);
                assigned++;
            }
        if (assigned == 0) throw new System.InvalidOperationException("No se encontró NavMeshSurface en la escena.");
    }
}
