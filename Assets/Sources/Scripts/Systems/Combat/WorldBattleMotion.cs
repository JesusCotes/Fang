using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// El recorrido mueve al personaje real. Los sprites temporales se reservan para clips de respaldo y saltos.
public class WorldBattleMotion : MonoBehaviour
{
    private SpriteRenderer source, proxy;
    private BaseCharacter actor;
    private Vector2 homeFacing;
    private BattleSpriteSampler sampler;
    private bool usingActorAnimator;
    private float progress, jumpHeight;
    private PlayerMovementController mover;
    private NavMeshAgent movingAgent;
    private bool agentWasStopped;
    private bool routeCompleted;
    public bool LastApproachSucceeded { get; private set; } = true;

    public IEnumerator Play(BaseCharacter attacker, BaseCharacter target, LayerMask obstacles, bool casting, Action impact,
        float windupSeconds = .22f, Action<float> windupProgress = null, bool melee = true, BattleEffect? castEffect = null)
    {
        StopPresentation();
        LastApproachSucceeded = true;
        if (attacker == null || target == null) { LastApproachSucceeded = false; yield break; }
        actor = attacker;
        Vector2 home = PositionOf(attacker);
        Vector2 facing = ((Vector2)(target.transform.position - attacker.transform.position)).normalized;
        if (facing.sqrMagnitude < .01f) facing = Vector2.down;
        homeFacing = facing;
        attacker.FaceBattleTarget(facing);
        if (attacker != target) target.FaceBattleTarget(-facing);

        var traveled = new List<Vector2> { home };
        bool jump = false;
        if (melee && attacker != target && !BattleApproachPlanner.InReach(attacker, target))
        {
            var offsets = BattleApproachPlanner.Plan(attacker, target, obstacles, out jump);
            if (offsets.Count < 2)
            {
                LastApproachSucceeded = false;
                StopPresentation();
                yield break;
            }
            var points = new List<Vector2>();
            foreach (Vector2 offset in offsets) points.Add(home + offset);
            yield return MoveRoute(points, obstacles, jump, traveled);
            if (!routeCompleted || !BattleApproachPlanner.InReach(attacker, target, .3f))
            {
                LastApproachSucceeded = false;
                Vector2 current = PositionOf(attacker);
                if (Vector2.Distance(traveled[traveled.Count - 1], current) > .045f) traveled.Add(current);
                yield return ReturnHome(traveled, obstacles, jump);
                StopPresentation();
                yield break;
            }
            facing = ((Vector2)(target.transform.position - attacker.transform.position)).normalized;
            if (facing.sqrMagnitude < .01f) facing = homeFacing;
            attacker.FaceBattleTarget(facing);
        }

        if (castEffect.HasValue) ShowCast(attacker, castEffect.Value);
        var profile = attacker.characterData.battleVisuals;
        float recovery = attacker == target ? 0f : traveled.Count > 1 ? .16f : .42f;
        usingActorAnimator = attacker.PlayActionAnimation(casting, facing, windupSeconds + recovery);
        if (!usingActorAnimator)
        {
            sampler = new BattleSpriteSampler(profile != null ? profile.ActionClip(casting, facing) : null);
            BeginProxy();
        }
        yield return AnimateProgress(windupSeconds, 0f, .35f, windupProgress);
        impact();
        if (recovery > 0f) yield return AnimateProgress(recovery, .35f, 1f);
        if (usingActorAnimator) attacker.StopActionAnimation();
        usingActorAnimator = false;
        EndProxy();
        if (traveled.Count > 1) yield return ReturnHome(traveled, obstacles, jump);
        StopPresentation();
    }

    private static Vector2 PositionOf(BaseCharacter character) =>
        character.CurrentType == CharacterType.Player && character.rb != null ? character.rb.position : (Vector2)character.transform.position;

    private IEnumerator MoveRoute(List<Vector2> points, LayerMask obstacles, bool jump, List<Vector2> traveled)
    {
        routeCompleted = false;
        if (actor == null || points.Count < 2) yield break;
        if (actor.CurrentType == CharacterType.Player)
        {
            mover = actor.GetComponent<PlayerMovementController>();
            if (mover == null || actor.rb == null) yield break;
        }
        else
        {
            movingAgent = actor.agent;
            if (movingAgent == null || !movingAgent.isActiveAndEnabled || !movingAgent.isOnNavMesh)
            { movingAgent = null; yield break; }
            agentWasStopped = movingAgent.isStopped;
            movingAgent.ResetPath();
            movingAgent.isStopped = false;
        }
        if (jump) BeginProxy();
        float speed = Mathf.Max(.1f, actor.characterData.battleApproachSpeed);
        var wait = new WaitForFixedUpdate();
        for (int i = 1; i < points.Count; i++)
        {
            Vector2 goal = points[i];
            float stalled = 0f;
            while (actor != null)
            {
                Vector2 current = PositionOf(actor);
                Vector2 delta = goal - current;
                if (delta.magnitude <= .045f) break;
                Vector2 step = Vector2.ClampMagnitude(delta, speed * Time.fixedDeltaTime);
                if (!BattleApproachPlanner.CanTraverse(actor, current, current + step, obstacles, jump))
                { StopActorMovement(); EndProxy(); yield break; }
                Vector2 direction = delta.normalized;
                // La locomoción actualiza la dirección sin forzar Idle en cada paso.
                // Cada Animator puede resolverla con sus propios clips o Blend Trees.
                if (mover != null) mover.MoveForBattle(step, speed, true);
                else if (movingAgent != null && movingAgent.isActiveAndEnabled && movingAgent.isOnNavMesh)
                {
                    movingAgent.Move((Vector3)step);
                    actor.UpdateAnimations(direction * .5f);
                }
                else { StopActorMovement(); EndProxy(); yield break; }
                if (jump)
                {
                    float total = Vector2.Distance(points[0], points[points.Count - 1]);
                    float t = total > .01f ? Mathf.Clamp01(Vector2.Distance(points[0], current) / total) : 1f;
                    jumpHeight = Mathf.Sin(t * Mathf.PI) * Mathf.Clamp(total * .2f, .35f, 1.2f);
                    SyncProxy();
                }
                yield return wait;
                if (actor == null) break;
                if (Vector2.Distance(current, PositionOf(actor)) < .0005f) stalled += Time.fixedDeltaTime;
                else stalled = 0f;
                if (stalled > .75f) { StopActorMovement(); EndProxy(); yield break; }
            }
            if (actor == null) { StopActorMovement(); EndProxy(); yield break; }
            traveled.Add(PositionOf(actor));
        }
        routeCompleted = true;
        StopActorMovement();
        EndProxy();
    }

    private IEnumerator ReturnHome(List<Vector2> traveled, LayerMask obstacles, bool jump)
    {
        if (actor == null || traveled.Count < 2) yield break;
        var reverse = new List<Vector2>(traveled);
        reverse.Reverse();
        reverse[0] = PositionOf(actor);
        yield return MoveRoute(reverse, obstacles, jump, new List<Vector2>());
        if (!routeCompleted && actor != null)
            Debug.LogWarning("El regreso del combate quedó bloqueado para " + actor.name);
    }

    private void StopActorMovement()
    {
        if (mover != null) mover.StopForBattle();
        mover = null;
        if (movingAgent != null && movingAgent.isActiveAndEnabled && movingAgent.isOnNavMesh)
        {
            movingAgent.ResetPath();
            movingAgent.isStopped = agentWasStopped;
        }
        movingAgent = null;
    }

    private IEnumerator AnimateProgress(float duration, float from, float to, Action<float> onProgress = null)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            onProgress?.Invoke(t);
            progress = Mathf.Lerp(from, to, t);
            SyncProxy();
            yield return null;
        }
    }

    private void BeginProxy()
    {
        if (actor == null || proxy != null) return;
        source = actor.GetComponentInChildren<SpriteRenderer>();
        if (source == null) return;
        BattleSpriteVisibility.Hide(source);
        var go = new GameObject("Battle visual", typeof(SpriteRenderer));
        go.transform.SetParent(source.transform, false);
        proxy = go.GetComponent<SpriteRenderer>();
        proxy.sortingLayerID = source.sortingLayerID;
        proxy.sortingOrder = source.sortingOrder;
        proxy.sharedMaterial = source.sharedMaterial;
        SyncProxy();
    }

    private void LateUpdate() => SyncProxy();

    private void SyncProxy()
    {
        if (source == null || proxy == null) return;
        proxy.sprite = sampler != null ? sampler.Sample(progress, source.sprite) : source.sprite;
        proxy.color = source.color;
        proxy.flipX = source.flipX;
        proxy.flipY = source.flipY;
        proxy.transform.position = source.transform.position + Vector3.up * jumpHeight;
    }

    private void EndProxy()
    {
        BattleSpriteVisibility.Release(source);
        if (proxy != null) Destroy(proxy.gameObject);
        source = proxy = null;
        sampler?.Dispose();
        sampler = null;
        jumpHeight = 0f;
    }

    public void ShowImpact(BaseCharacter target, BattleEffect effect, float amount, bool defeated, Vector2 facing, bool reaction = true, bool periodic = false)
    {
        if (target == null) return;
        var go = new GameObject("Battle feedback");
        go.transform.SetParent(transform, false);
        go.AddComponent<BattleImpactVisual>().Initialize(target, effect, amount, defeated, facing, reaction, false, periodic);
    }

    public void ShowCast(BaseCharacter caster, BattleEffect effect, Vector3? visualPosition = null)
    {
        if (caster == null) return;
        var go = new GameObject("Battle cast");
        go.transform.SetParent(transform, false);
        go.AddComponent<BattleImpactVisual>().Initialize(caster, effect, 0, false, Vector2.down, false, true, false, visualPosition);
    }

    public void StopPresentation()
    {
        StopActorMovement();
        if (usingActorAnimator && actor != null) actor.StopActionAnimation();
        usingActorAnimator = false;
        EndProxy();
        if (actor != null)
        {
            actor.UpdateAnimations(Vector2.zero);
            actor.FaceBattleTarget(homeFacing);
        }
        actor = null;
        progress = 0f;
    }

    public void ClearEffects()
    {
        foreach (var visual in GetComponentsInChildren<BattleImpactVisual>(true))
            if (visual != null) Destroy(visual.gameObject);
    }

    private void OnDisable()
    {
        StopPresentation();
        ClearEffects();
    }
}

// Varias presentaciones pueden ocultar el mismo sprite. Solo la última lo restaura.
internal static class BattleSpriteVisibility
{
    private sealed class Entry
    {
        public int Owners;
        public bool OriginallyHidden;
    }

    private static readonly Dictionary<SpriteRenderer, Entry> hidden = new Dictionary<SpriteRenderer, Entry>();

    public static void Hide(SpriteRenderer sprite)
    {
        if (sprite == null) return;
        if (!hidden.TryGetValue(sprite, out var entry))
        {
            entry = new Entry { OriginallyHidden = sprite.forceRenderingOff };
            hidden.Add(sprite, entry);
        }
        entry.Owners++;
        sprite.forceRenderingOff = true;
    }

    public static void Release(SpriteRenderer sprite)
    {
        if (ReferenceEquals(sprite, null) || !hidden.TryGetValue(sprite, out var entry)) return;
        if (--entry.Owners > 0) return;
        hidden.Remove(sprite);
        if (sprite != null) sprite.forceRenderingOff = entry.OriginallyHidden;
    }
}
