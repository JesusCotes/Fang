using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BattleManager))]
public sealed class BattleManagerEditor : Editor
{
    public const string RulesAssetPath = "Assets/Resources/Combat/BattleRules.asset";

    [MenuItem("Tools/Fang/Combate/Reglas globales")]
    private static void SelectRules()
    {
        var rules = AssetDatabase.LoadAssetAtPath<BattleRules>(RulesAssetPath);
        if (rules == null) { Debug.LogError("No se encontró " + RulesAssetPath); return; }
        Selection.activeObject = rules;
        EditorGUIUtility.PingObject(rules);
    }

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("La configuración de combate se comparte entre todas las escenas.", MessageType.Info);
        if (GUILayout.Button("Abrir reglas globales")) SelectRules();
        DrawDefaultInspector();
    }
}
