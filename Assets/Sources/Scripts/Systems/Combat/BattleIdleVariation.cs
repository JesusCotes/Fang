using UnityEngine;

// Cada combatiente conserva su propio reloj, incluso si comparte perfil con otro.
internal sealed class BattleIdleVariation
{
    private static readonly System.Random random = new System.Random();
    private static readonly int Idle = Animator.StringToHash("Base Layer.Locomotion.Idle_Attack");
    private static readonly int Speed = Animator.StringToHash("Speed");
    private readonly Animator animator;
    private readonly CharacterAnimator facing;
    private readonly SpriteRenderer sprite;
    private readonly BattleVisualProfile profile;
    public BattleParticipant Actor { get; }
    private float remaining, previousCharge;
    private bool attempted;
    private int playing;
    private Vector2 direction;

    public BattleIdleVariation(BattleParticipant actor, BaseCharacter view)
    {
        Actor = actor;
        animator = view.GetComponent<Animator>();
        facing = view.GetComponent<CharacterAnimator>();
        sprite = view.GetComponentInChildren<SpriteRenderer>();
        profile = view.characterData.battleVisuals;
        ResetCharge();
    }

    private void ResetCharge()
    {
        attempted = false;
        remaining = Mathf.Lerp(profile.minDelay, Mathf.Max(profile.minDelay, profile.maxDelay),
            (float)random.NextDouble());
    }

    public void Stop()
    {
        if (playing != 0 && facing && facing.Ready && animator.HasState(0, Idle) &&
            animator.GetCurrentAnimatorStateInfo(0).fullPathHash == playing)
            animator.Play(Idle, 0, 0f);
        playing = 0;
    }

    public void Tick(BattleTimeGauge gauge, bool available, float delta)
    {
        if (!facing || !facing.Ready || !sprite) return;
        float charge = gauge.Progress(Actor);
        if (charge < previousCharge) ResetCharge();
        previousCharge = charge;
        if (!available || !profile.enableIdleVariation || Actor.IsDefeated || Actor.IsStunned ||
            Actor.IsBroken || Actor.IsGuarding || charge >= 1f ||
            (sprite.forceRenderingOff && !BattleSpriteVisibility.OnlyLevitation(sprite)) || !sprite.enabled ||
            facing.DefeatActive || (facing.Supports(Speed, AnimatorControllerParameterType.Float) && animator.GetFloat("Speed") > .01f))
        {
            Stop();
            return;
        }
        int current = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        if (playing != 0)
        {
            if (current != playing) playing = 0;
            else if (direction != facing.FacingDirection) Stop();
        }
        if (attempted || current != Idle || animator.IsInTransition(0) || delta <= 0f) return;
        remaining -= delta;
        if (remaining > 0f || charge * 100f < profile.minimumAtbPercent) return;
        attempted = true;
        if (random.Next(100) >= profile.chancePercent) return;
        direction = facing.FacingDirection;
        string side = direction == Vector2.up ? "Back" : direction == Vector2.left ? "Left" :
            direction == Vector2.right ? "Right" : "Front";
        int state = Animator.StringToHash("Base Layer." + profile.idleVariationState + "." + side);
        if (!animator.HasState(0, state)) return;
        playing = state;
        facing.SetFloat("IdleVariationSpeed", Mathf.Max(.1f, profile.idleVariationSpeed));
        animator.Play(state, 0, 0f);
    }
}
