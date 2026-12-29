using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleSpriteFrameLibrary : ScriptableObject
{
    [Serializable]
    public class Frames
    {
        public AnimationClip clip;
        public Sprite[] sprites;
        public float[] times;
        public bool mirrorX;
    }

    public List<Frames> clips = new List<Frames>();
    private Dictionary<AnimationClip, Frames> lookup;
    private static BattleSpriteFrameLibrary instance;

    public static BattleSpriteFrameLibrary Load()
    {
        if (instance == null) instance = Resources.Load<BattleSpriteFrameLibrary>("BattleSpriteFrameLibrary");
        return instance;
    }

    public bool TrySample(AnimationClip clip, float progress, out Sprite sprite)
    {
        sprite = null;
        if (clip == null) return false;
        if (lookup == null)
        {
            lookup = new Dictionary<AnimationClip, Frames>();
            foreach (var entry in clips)
                if (entry != null && entry.clip != null) lookup[entry.clip] = entry;
        }
        if (!lookup.TryGetValue(clip, out var frames) || frames.sprites == null ||
            frames.times == null || frames.sprites.Length == 0) return false;
        float time = Mathf.Clamp01(progress) * clip.length;
        int index = 0;
        for (int i = 1; i < frames.times.Length && i < frames.sprites.Length; i++)
        {
            if (frames.times[i] > time) break;
            index = i;
        }
        sprite = frames.sprites[index];
        return sprite != null;
    }

    public bool TryGetMirror(AnimationClip clip, out bool mirror)
    {
        mirror = false;
        if (clip == null) return false;
        if (lookup == null) TrySample(clip, 0f, out _);
        if (lookup == null || !lookup.TryGetValue(clip, out var frames)) return false;
        mirror = frames.mirrorX;
        return true;
    }
}
