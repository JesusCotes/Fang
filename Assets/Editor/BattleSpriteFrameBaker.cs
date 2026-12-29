using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BattleSpriteFrameBaker
{
    [MenuItem("Tools/Combat/Rebuild Sprite Frame Library")]
    public static void Rebuild()
    {
        const string path = "Assets/Resources/BattleSpriteFrameLibrary.asset";
        var library = AssetDatabase.LoadAssetAtPath<BattleSpriteFrameLibrary>(path);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<BattleSpriteFrameLibrary>();
            AssetDatabase.CreateAsset(library, path);
        }
        var unique = new HashSet<AnimationClip>();
        foreach (string guid in AssetDatabase.FindAssets("t:BattleVisualProfile"))
        {
            var profile = AssetDatabase.LoadAssetAtPath<BattleVisualProfile>(AssetDatabase.GUIDToAssetPath(guid));
            if (profile == null) continue;
            foreach (var directions in new[] { profile.attack, profile.cast, profile.hurt,
                         profile.electricHurt, profile.heal, profile.defeat })
            {
                if (directions == null) continue;
                foreach (var clip in new[] { directions.front, directions.back, directions.left, directions.right })
                    if (clip != null) unique.Add(clip);
            }
        }
        library.clips.Clear();
        foreach (var clip in unique)
        {
            var keys = new List<ObjectReferenceKeyframe>();
            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                if (binding.type != typeof(SpriteRenderer) || binding.propertyName != "m_Sprite" ||
                    !string.IsNullOrEmpty(binding.path)) continue;
                keys.AddRange(AnimationUtility.GetObjectReferenceCurve(clip, binding));
                break;
            }
            if (keys.Count == 0) continue;
            keys.Sort((a, b) => a.time.CompareTo(b.time));
            var entry = new BattleSpriteFrameLibrary.Frames { clip = clip };
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                if (binding.type == typeof(Transform) && binding.path == "" && binding.propertyName == "m_LocalScale.x")
                {
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    if (curve != null && curve.length > 0) entry.mirrorX = curve.Evaluate(0f) < 0f;
                }
            entry.sprites = new Sprite[keys.Count];
            entry.times = new float[keys.Count];
            for (int i = 0; i < keys.Count; i++)
            {
                entry.sprites[i] = keys[i].value as Sprite;
                entry.times[i] = keys[i].time;
            }
            library.clips.Add(entry);
        }
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }
}

public class BattleSpriteFrameImport : AssetPostprocessor
{
    private static bool queued;

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        foreach (string path in imported)
        {
            if (!path.EndsWith(".anim") &&
                AssetDatabase.LoadAssetAtPath<BattleVisualProfile>(path) == null) continue;
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += () =>
            {
                queued = false;
                BattleSpriteFrameBaker.Rebuild();
            };
            return;
        }
    }
}
