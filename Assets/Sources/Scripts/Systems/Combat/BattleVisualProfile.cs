using System;
using UnityEngine;

public enum EnemyDeathMode
{
    [InspectorName("Al terminar la acción")] Default,
    [InspectorName("Caer y desvanecerse")] Fade,
    [InspectorName("Hasta terminar el combate")] UntilVictory,
    [InspectorName("Conservar en la escena")] UntilSceneUnload
}

[Serializable]
public class BattleDirectionalClips
{
    public AnimationClip front, back, left, right;
    [Tooltip("Si falta esta dirección, usar la alternativa universal en vez de otro clip.")]
    public bool requireExactDirection;

    public AnimationClip ForDirection(Vector2 direction)
    {
        AnimationClip clip = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
            ? (direction.x < 0 ? left : right) : (direction.y < 0 ? front : back);
        if (requireExactDirection || clip != null) return clip;
        return front != null ? front : back != null ? back : left != null ? left : right;
    }
}

[CreateAssetMenu(fileName = "BattleVisualProfile", menuName = "RPG/Combat/Visual Profile")]
public class BattleVisualProfile : ScriptableObject
{
    [Tooltip("Mantener esta forma de frente sin alterar la dirección lógica ni el espejo del personaje base.")]
    public bool fixedFront;

    public BattleDirectionalClips attack = new BattleDirectionalClips();
    public BattleDirectionalClips cast = new BattleDirectionalClips();
    [Tooltip("Inicio de Shoot en el clip Cast normalizado. Cero conserva el ritmo original.")]
    [Range(0f, .95f)] public float castReleasePoint;
    [Tooltip("Segundos hasta el impacto de hechizos sin ventana de parry.")]
    [Min(.1f)] public float castWindupSeconds = 1.2f;
    [Tooltip("Ajuste del origen de los hechizos en unidades de mundo. X apunta hacia el objetivo.")]
    public Vector2 castOriginOffset;
    public BattleDirectionalClips hurt = new BattleDirectionalClips();
    [Tooltip("Actívalo si el primer fotograma de Hurt es el golpe y los siguientes son eléctricos.")]
    public bool splitHurtElectricFrames;
    [Tooltip("Opcional. Si falta, se usa Hurt con el destello eléctrico superpuesto.")]
    public BattleDirectionalClips electricHurt = new BattleDirectionalClips();
    public BattleDirectionalClips heal = new BattleDirectionalClips();
    public BattleDirectionalClips defeat = new BattleDirectionalClips();

    [Header("Desplazamiento cuerpo a cuerpo")]
    [Tooltip("Deslizarse en línea recta al atacar y regresar, usando Battle Approach Speed. Tiene prioridad sobre la teletransportación.")]
    public bool glideDuringMelee;
    public bool teleportInsteadOfJump;
    [Tooltip("Variante B: concentra el cuerpo y la luz en una línea vertical.")]
    public bool dimensionalTeleport;
    [Tooltip("Poses al cerrar la capa. Se reproducen al revés al aparecer. Vacío usa el sprite actual.")]
    public Sprite[] teleportFrames;
    [Tooltip("Ajuste horizontal en píxeles por pose antes del espejo.")]
    public float[] teleportOffsets;
    [Min(.05f)] public float vanishSeconds = .44f;
    [Min(0)] public float invisibleSeconds = .12f;
    [Min(.05f)] public float appearSeconds = .44f;
    public Color teleportColor = new Color(.73f, .36f, 1f);
    [Range(0, 96)] public int teleportParticles = 46;
    [Range(0, 1)] public float teleportFlash = .35f;

    [Header("Variación de espera en combate")]
    public bool enableIdleVariation;
    [Tooltip("Submáquina con estados Front, Back, Left y Right. Usa IdleVariationSpeed como multiplicador.")]
    public string idleVariationState = "Prepare";
    [Min(0)] public float minDelay = 3f;
    [Min(0)] public float maxDelay = 8f;
    [Tooltip("Una sola oportunidad por carga del ATB.")]
    [Range(0, 100)] public int chancePercent = 70;
    [Range(0, 100)] public int minimumAtbPercent = 30;
    [Min(.1f)] public float idleVariationSpeed = 1f;

    [Header("Aturdimiento")]
    public bool enableStunnedAnimation;
    [Tooltip("Submáquina direccional con clips en bucle sin salida automática.")]
    public string stunnedState = "Stunned";
    [Min(.1f)] public float stunnedSpeed = 1f;

    [Header("Defensa y ruptura")]
    [Tooltip("Nombre de la submáquina direccional. Vacío conserva el reposo habitual.")]
    public string guardState;
    public string breakState;

    [Header("Muerte como enemigo")]
    public EnemyDeathMode enemyDeathMode;
    [Min(0)] public float deathHitDuration = .15f;
    [Min(0)] public float deathHoldDuration = 1.2f;
    [Min(0)] public float deathFadeDuration = .6f;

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
