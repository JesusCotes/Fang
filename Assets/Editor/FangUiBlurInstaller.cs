using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class FangUiBlurInstaller
{
    [MenuItem("Tools/Fang/UI/Instalar blur compartido")]
    public static void Install()
    {
        const string root = "Assets/Resources/UI/FangTheme/";
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(root + "BlurScene.shader");
        var glassShader = AssetDatabase.LoadAssetAtPath<Shader>(root + "Glass.shader");
        if (shader == null || glassShader == null) throw new InvalidOperationException("Faltan los shaders de UI.");
        var blur = MaterialAt(root + "BlurScene.mat", shader);
        MaterialAt(root + "Glass.mat", glassShader);
        var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Rendering/My URP 2D Data.asset");
        if (data == null) throw new InvalidOperationException("No se encontró el renderer 2D de Fang.");
        foreach (var existing in data.rendererFeatures)
            if (existing is FangUiBlurFeature) return;
        var feature = ScriptableObject.CreateInstance<FangUiBlurFeature>();
        feature.name = "Fang UI Blur";
        var featureData = new SerializedObject(feature);
        featureData.FindProperty("blurMaterial").objectReferenceValue = blur;
        featureData.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.AddObjectToAsset(feature, data);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id);
        var serialized = new SerializedObject(data);
        var features = serialized.FindProperty("m_RendererFeatures");
        var map = serialized.FindProperty("m_RendererFeatureMap");
        int index = features.arraySize;
        features.arraySize++;
        features.GetArrayElementAtIndex(index).objectReferenceValue = feature;
        map.arraySize = features.arraySize;
        map.GetArrayElementAtIndex(index).longValue = id;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log("Fang UI Blur instalado en el renderer 2D.");
    }

    private static Material MaterialAt(string path, Shader shader)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
