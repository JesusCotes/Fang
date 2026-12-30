using System;
using UnityEngine;

[Serializable]
public class BattleDirectionalClips
{
    public AnimationClip front, back, left, right;

    public AnimationClip ForDirection(Vector2 direction)
    {
        AnimationClip clip = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
            ? (direction.x < 0 ? left : right) : (direction.y < 0 ? front : back);
        return clip != null ? clip : front != null ? front : back != null ? back : left != null ? left : right;
    }
}

[CreateAssetMenu(fileName = "BattleVisualProfile", menuName = "RPG/Combat/Visual Profile")]
public class BattleVisualProfile : ScriptableObject
{
    public BattleDirectionalClips attack = new BattleDirectionalClips();
    public BattleDirectionalClips cast = new BattleDirectionalClips();
    public BattleDirectionalClips hurt = new BattleDirectionalClips();
    [Tooltip("Actívalo si el primer fotograma de Hurt es el golpe y los siguientes son eléctricos.")]
    public bool splitHurtElectricFrames;
    [Tooltip("Opcional. Si falta, se usa Hurt con el destello eléctrico superpuesto.")]
    public BattleDirectionalClips electricHurt = new BattleDirectionalClips();
    public BattleDirectionalClips heal = new BattleDirectionalClips();
    public BattleDirectionalClips defeat = new BattleDirectionalClips();

    public AnimationClip ActionClip(bool casting, Vector2 direction)
    {
        var clips = casting ? cast : attack;
        return clips?.ForDirection(direction);
    }

    public AnimationClip ReactionClip(BattleEffect effect, bool defeated, Vector2 direction, BattleHitReaction reaction = BattleHitReaction.Standard)
    {
        if (!defeated && effect == BattleEffect.Damage && reaction == BattleHitReaction.Electric)
        {
            var electric = electricHurt?.ForDirection(direction);
            if (electric != null) return electric;
        }
        var clips = defeated ? defeat : effect == BattleEffect.Heal || effect == BattleEffect.Revive || effect == BattleEffect.Mana ||
            effect == BattleEffect.Regeneration ? heal : hurt;
        return clips?.ForDirection(direction);
    }
}

// Muestrea únicamente el sprite de un clip en un objeto invisible.
// El Animator de exploración permanece activo y conserva su estado.
public sealed class BattleSpriteSampler : IDisposable
{
    private GameObject sampleObject;
    private SpriteRenderer renderer;
    private readonly AnimationClip clip;

    public BattleSpriteSampler(AnimationClip animation)
    {
        clip = animation;
        if (clip == null) return;
        sampleObject = new GameObject("Battle sprite sample");
        renderer = sampleObject.AddComponent<SpriteRenderer>();
        renderer.enabled = false;
        sampleObject.hideFlags = HideFlags.DontSave;
    }

    public Sprite Sample(float progress, Sprite fallback)
    {
        if (clip != null)
        {
            var library = BattleSpriteFrameLibrary.Load();
            if (library != null && library.TrySample(clip, progress, out Sprite frame)) return frame;
        }
        if (clip == null || sampleObject == null) return fallback;
        clip.SampleAnimation(sampleObject, Mathf.Clamp01(progress) * clip.length);
        return renderer.sprite != null ? renderer.sprite : fallback;
    }

    public bool TryGetMirror(out bool mirror)
    {
        mirror = false;
        var library = BattleSpriteFrameLibrary.Load();
        return library != null && library.TryGetMirror(clip, out mirror);
    }

    public void Dispose()
    {
        if (sampleObject != null) UnityEngine.Object.Destroy(sampleObject);
        sampleObject = null;
    }
}
