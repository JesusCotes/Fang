using UnityEngine;

// La forma solo vive en el combate. El rol, el inventario y la identidad pertenecen al actor.
[DisallowMultipleComponent, RequireComponent(typeof(BaseCharacter), typeof(Animator))]
public sealed class BattleForm : MonoBehaviour
{
    public enum DurationMode { UntilBattleEnds, Timed }
    [SerializeField] private CharacterData formData;
    [SerializeField] private RuntimeAnimatorController controller;
    [SerializeField] private AnimationClip transformation;
    [SerializeField, Range(0, 1), Tooltip("Fracción de vida para transformar al enemigo una vez por batalla. Cero desactiva el cambio automático.")]
    private float enemyHealthThreshold = .5f;
    [SerializeField] private DurationMode duration;
    [SerializeField, Min(.1f)] private float durationSeconds = 30f;
    [Header("Dimensiones y levitación en combate")]
    [SerializeField, Min(.05f)] private float bodyRadius = .62f;
    [SerializeField, Tooltip("Rectángulo visible respecto al pivote en píxeles, sin márgenes transparentes. Cero usa el sprite completo.")]
    private Rect visiblePixels;

    internal bool TryGetFormationBounds(Vector3 position, SpriteRenderer renderer, out Bounds bounds)
    {
        bounds = default;
        if (!Active || visiblePixels.width <= 0 || visiblePixels.height <= 0 || !renderer.sprite) return false;
        Vector3 scale = transform.lossyScale / renderer.sprite.pixelsPerUnit;
        float lift = heightPixels + oscillationPixels;
        Vector2 center = visiblePixels.center + Vector2.up * (lift * .5f);
        Vector2 size = visiblePixels.size + Vector2.up * lift;
        bounds = new Bounds(position + Vector3.Scale(center, scale),
            new Vector3(size.x * Mathf.Abs(scale.x), size.y * Mathf.Abs(scale.y), .2f));
        return true;
    }
    [Min(0)] public float heightPixels = 8f;
    [Min(0)] public float oscillationPixels = 2f;
    [Min(.1f)] public float periodSeconds = 2f;
    [Min(.1f)] public float shadowScale = 1.6f;

    public bool StartTransformed { get; set; }
    public bool Active => original != null;
    public float RemainingSeconds { get; private set; }
    private BaseCharacter actor;
    private CharacterData original, instance;
    private Animator animator;
    private RuntimeAnimatorController baseController;
    private CircleCollider2D body;
    private float baseRadius;
    private BattleParticipant participant;
    internal BattleParticipant Owner => Time.time >= transformationEnd ? participant : null;
    private float transformationEnd;

    internal bool CanTransform => isActiveAndEnabled && !Active && formData && controller;

    internal bool ShouldTransform(BattleParticipant owner) => CanTransform && !owner.IsDefeated &&
        owner.CurrentHealth <= owner.Data.maxHealth * enemyHealthThreshold;

    internal float Begin(LayerMask obstacles, BattleParticipant owner = null)
    {
        actor = GetComponent<BaseCharacter>();
        if ((owner == null && !StartTransformed) || !CanTransform || actor.currentHealth <= 0 ||
            actor.characterState != CharacterState.Battle) return 0;

        original = actor.characterData;
        instance = Instantiate(formData);
        instance.characterType = original.characterType;
        instance.initialNPCRole = original.initialNPCRole;
        actor.currentHealth = Rescale(actor.currentHealth, original.maxHealth, instance.maxHealth);
        actor.currentMana = Rescale(actor.currentMana, original.maxMana, instance.maxMana);
        actor.characterData = instance;
        if (owner != null)
        {
            Bind(owner);
            owner.ChangeForm(instance);
            actor.currentHealth = owner.CurrentHealth;
            actor.currentMana = owner.CurrentMana;
        }
        body = System.Array.Find(GetComponents<CircleCollider2D>(), c => !c.isTrigger);
        if (body)
        {
            baseRadius = body.radius;
            body.radius = bodyRadius;
            if (!BattleApproachPlanner.CanLand(actor, transform.position, obstacles | original.obstacleLayer))
                body.radius = baseRadius;
        }
        animator = GetComponent<Animator>();
        baseController = animator.runtimeAnimatorController;
        animator.runtimeAnimatorController = controller;
        RemainingSeconds = Mathf.Max(.1f, durationSeconds);
        int state = Animator.StringToHash("Base Layer.Transformation.Transform");
        bool play = transformation && animator.isActiveAndEnabled && animator.HasState(0, state);
        if (play) animator.Play(state, 0, 0f);
        if (animator.isActiveAndEnabled) animator.Update(0f);
        float delay = play ? transformation.length : 0f;
        transformationEnd = Time.time + delay;
        return delay;
    }

    internal static float Rescale(float value, float from, float to) =>
        from > 0 ? Mathf.Clamp01(value / from) * to : 0;

    internal void Bind(BattleParticipant owner) => participant = owner;

    internal bool Advance(float seconds)
    {
        if (!Active || duration != DurationMode.Timed) return false;
        RemainingSeconds = Mathf.Max(0, RemainingSeconds - seconds);
        if (RemainingSeconds > 0) return false;
        Revert();
        return true;
    }

    internal void Revert()
    {
        if (!Active) return;
        if (participant != null)
        {
            participant.ChangeForm(original);
            actor.currentHealth = participant.CurrentHealth;
            actor.currentMana = participant.CurrentMana;
        }
        else
        {
            actor.currentHealth = Rescale(actor.currentHealth, instance.maxHealth, original.maxHealth);
            actor.currentMana = Rescale(actor.currentMana, instance.maxMana, original.maxMana);
        }
        actor.characterData = original;
        if (body) body.radius = baseRadius;
        actor.StopActionAnimation();
        animator.runtimeAnimatorController = baseController;
        if (animator.isActiveAndEnabled) animator.Update(0f);
        participant = null;
        original = null;
        RemainingSeconds = 0;
        Destroy(instance);
        instance = null;
    }

    private void LateUpdate()
    {
        if (Active && actor.characterState == CharacterState.Exploration) Revert();
    }

    private void OnDisable() => Revert();
}
