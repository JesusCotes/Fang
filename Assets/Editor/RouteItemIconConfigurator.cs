using UnityEditor;
using UnityEngine;

public static class RouteItemIconConfigurator
{
    [MenuItem("Tools/Fang/Route Art/Assign Item Icons")]
    private static void AssignIcons()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Exit Play Mode before configuring icons.");
            return;
        }

        var key = AssetDatabase.LoadAssetAtPath<WorldItemDefinition>("Assets/Resources/Quests/LlaveGuardia.asset");
        var badge = AssetDatabase.LoadAssetAtPath<WorldItemDefinition>("Assets/Resources/Quests/InsigniaCorredor.asset");
        var keyIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Icons/Llave.png");
        var badgeIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Icons/Insignia.png");
        if (key == null || badge == null || keyIcon == null || badgeIcon == null)
        {
            Debug.LogError("Route items or sprites are missing. Check the assets before assigning icons.");
            return;
        }

        if (key.icon == keyIcon && badge.icon == badgeIcon)
        {
            Debug.Log("Route item icons are already assigned.");
            return;
        }
        if (!EditorUtility.DisplayDialog("Assign Route Item Icons",
            "Update the key and badge icons in their item definitions.", "Assign", "Cancel")) return;

        Undo.RecordObjects(new Object[] { key, badge }, "Assign Route Item Icons");
        key.icon = keyIcon;
        badge.icon = badgeIcon;
        EditorUtility.SetDirty(key);
        EditorUtility.SetDirty(badge);
        AssetDatabase.SaveAssetIfDirty(key);
        AssetDatabase.SaveAssetIfDirty(badge);
    }
}
