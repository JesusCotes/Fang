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
    private CharacterVisualFallbacks fallback;
    private Vector2 actionFacing;
    private bool fallbackCast;
    private SpriteRenderer castGlow;
    private bool usingActorAnimator;
    private bool usingJumpAnimator;
    private BattleTeleportVisual teleport;
    private float progress, jumpHeight;
    private PlayerMovementController mover;
    private NavMeshAgent movingAgent;
    private bool agentWasStopped;
    private bool routeCompleted;
    private bool jumpInFlight;
    private Vector2 jumpStart;
    private NavMeshAgent jumpAgent;
    private bool jumpAgentUpdatePosition, jumpAgentStopped;
    private readonly List<Collider2D> jumpColliders = new List<Collider2D>();
    public bool LastApproachSucceeded { get; private set; } = true;

    public IEnumerator Play(BaseCharacter attacker, BaseCharacter target, LayerMask obstacles, bool casting, Action impact,
        float windupSeconds = .22f, Action<float> windupProgress = null, bool melee = true, BattleEffect? castEffect = null,
        Func<bool> followUpReady = null, Action followUpImpact = null, Vector2? aimPosition = null,
        BattleDirectionalClips actionClips = null, float launchAt = -1f)
    {
        StopPresentation();
        LastApproachSucceeded = true;
        if (attacker == null || target == null) { LastApproachSucceeded = false; yield break; }
        actor = attacker;
        Vector2 home = PositionOf(attacker);
        Vector2 facing = (aimPosition ?? (Vector2)target.transform.position) - (Vector2)attacker.transform.position;
        facing.Normalize();
        if (facing.sqrMagnitude < .01f) facing = Vector2.down;
        homeFacing = facing;
        attacker.FaceBattleTarget(facing);
        if (attacker != target) target.FaceBattleTarget(-facing);

        var traveled = new List<Vector2> { home };
        bool jump = false;
        if (melee && attacker != target && !BattleApproachPlanner.InReach(attacker, target))
        {
            List<Vector2> offsets;
            var visuals = attacker.characterData.battleVisuals;
            bool glide = visuals && visuals.glideDuringMelee;
            if (BattleApproachPlanner.TryDirectJump(attacker, target, obstacles, out Vector2 landing, glide))
            {
                offsets = new List<Vector2> { Vector2.zero, landing - home };
                jump = true;
            }
            else offsets = BattleApproachPlanner.Plan(attacker, target, obstacles, out jump);
            if (offsets.Count < 2)
            {
                LastApproachSucceeded = false;
                StopPresentation();
                yield break;
            }
            var points = new List<Vector2>();
            foreach (Vector2 offset in offsets) points.Add(home + offset);
            bool requiredJump = jump;
            float routeLength = 0f;
            for (int i = 1; i < points.Count; i++) routeLength += Vector2.Distance(points[i - 1], points[i]);
            bool useJump = glide || requiredJump || routeLength >= Mathf.Max(.1f, attacker.characterData.battleJumpMinDistance);
            jump = useJump;
            yield return MoveRoute(points, obstacles, useJump, traveled);
            if (!routeCompleted || !BattleApproachPlanner.InReach(attacker, target, .3f))
            {
                LastApproachSucceeded = false;
                Vector2 current = PositionOf(attacker);
                if (Vector2.Distance(traveled[traveled.Count - 1], current) > .045f) traveled.Add(current);
                yield return ReturnHome(traveled, obstacles, jump, target);
                StopPresentation();
                yield break;
            }
            facing = ((Vector2)(target.transform.position - attacker.transform.position)).normalized;
            if (facing.sqrMagnitude < .01f) facing = homeFacing;
            attacker.FaceBattleTarget(facing);
        }

        // Deja que se lea la posición antes de iniciar la acción.
        if (traveled.Count > 1) yield return new WaitForSeconds(.18f);
        if (castEffect.HasValue) ShowCast(attacker, castEffect.Value);
        float recovery = attacker == target ? .15f : traveled.Count > 1 ? .32f : .42f;
        BeginActionVisual(casting, facing, windupSeconds + recovery, actionClips?.ForDirection(facing));
        var castAnimator = launchAt >= 0f && usingActorAnimator ? attacker.GetComponent<CharacterAnimator>() : null;
        float release = launchAt >= 0f ? attacker.characterData.battleVisuals.castReleasePoint : 0f;
        float impactFrame = launchAt >= 0f ? Mathf.Lerp(release, 1f, .6f) : .6f;
        yield return AnimateProgress(windupSeconds, 0f, impactFrame, windupProgress, castAnimator, launchAt, release);
        impact();
        if (recovery > 0f) yield return AnimateProgress(recovery, impactFrame, 1f, null, castAnimator);
        if (usingActorAnimator) attacker.StopActionAnimation();
        usingActorAnimator = false;
        EndProxy();
        if (attacker != null && target != null && followUpImpact != null && followUpReady != null && followUpReady())
        {
            // El segundo ataque se anima en el mismo lugar antes del regreso.
            const float secondWindup = .16f, secondRecovery = .20f;
            BeginActionVisual(false, facing, secondWindup + secondRecovery);
            yield return AnimateProgress(secondWindup, 0f, .6f);
            if (target != null) followUpImpact();
            yield return AnimateProgress(secondRecovery, .6f, 1f);
            if (usingActorAnimator && attacker != null) attacker.StopActionAnimation();
            usingActorAnimator = false;
            EndProxy();
        }
        // El regreso usa el traslado aéreo del perfil incluso tras una aproximación a pie.
        if (traveled.Count > 1) yield return ReturnHome(traveled, obstacles, true, target);
        StopPresentation();
    }

    private static Vector2 PositionOf(BaseCharacter character) =>
        character.CurrentType == CharacterType.Player && character.rb != null ? character.rb.position : (Vector2)character.transform.position;

    private IEnumerator MoveRoute(List<Vector2> points, LayerMask obstacles, bool jump, List<Vector2> traveled, BaseCharacter lookTarget = null)
    {
        routeCompleted = false;
        if (actor == null || points.Count < 2) yield break;
        if (jump)
        {
            // Ambos desplazamientos utilizan la misma validación de destino.
            yield return JumpDirect(points[0], points[points.Count - 1], obstacles, traveled, lookTarget);
            yield break;
        }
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
        float totalLength = 0f;
        for (int i = 1; i < points.Count; i++) totalLength += Vector2.Distance(points[i - 1], points[i]);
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
                { StopRoutePresentation(); yield break; }
                Vector2 direction = delta.normalized;
                // La locomoción actualiza la dirección sin forzar Idle en cada paso.
                // Cada Animator puede resolverla con sus propios clips o Blend Trees.
                if (mover != null) mover.MoveForBattle(step, speed, true);
                else if (movingAgent != null && movingAgent.isActiveAndEnabled && movingAgent.isOnNavMesh)
                {
                    movingAgent.Move((Vector3)step);
                    actor.UpdateAnimations(direction * .5f);
                }
                else { StopRoutePresentation(); yield break; }
                yield return wait;
                if (actor == null) break;
                if (Vector2.Distance(current, PositionOf(actor)) < .0005f) stalled += Time.fixedDeltaTime;
                else stalled = 0f;
                if (stalled > .75f) { StopRoutePresentation(); yield break; }
            }
            if (actor == null) { StopRoutePresentation(); yield break; }
            traveled.Add(PositionOf(actor));
        }
        routeCompleted = true;
        StopRoutePresentation();
    }

    private IEnumerator JumpDirect(Vector2 start, Vector2 landing, LayerMask obstacles, List<Vector2> traveled, BaseCharacter lookTarget)
    {
        if (!BattleApproachPlanner.CanLand(actor, landing, obstacles)) yield break;
        var landingShape = BattleApproachPlanner.CaptureLandingShape(actor);
        if (actor.CurrentType != CharacterType.Player)
        {
            jumpAgent = actor.agent;
            if (jumpAgent == null || !jumpAgent.isActiveAndEnabled || !jumpAgent.isOnNavMesh)
            { jumpAgent = null; yield break; }
            jumpAgentUpdatePosition = jumpAgent.updatePosition;
            jumpAgentStopped = jumpAgent.isStopped;
            jumpAgent.ResetPath();
            jumpAgent.isStopped = true;
            jumpAgent.updatePosition = false;
        }
        else if (actor.rb == null) yield break;

        jumpStart = PositionOf(actor);
        jumpInFlight = true;
        // Durante el vuelo el cuerpo no empuja cajas ni activa zonas de paso.
        foreach (var collider in actor.GetComponentsInChildren<Collider2D>())
            if (collider.enabled && collider.GetComponentInParent<BaseCharacter>() == actor)
            { jumpColliders.Add(collider); collider.enabled = false; }

        Vector2 facing = lookTarget != null ? PositionOf(lookTarget) - jumpStart : landing - start;
        var profile = actor.characterData.battleVisuals;
        bool glide = profile && profile.glideDuringMelee;
        float speed = glide ? actor.characterData.battleApproachSpeed : actor.characterData.battleJumpSpeed;
        float duration = Mathf.Max(.18f, Vector2.Distance(start, landing) / Mathf.Max(.1f, speed));
        if (!glide && profile && profile.teleportInsteadOfJump)
        {
            actor.FaceBattleTarget(facing);
            BeginProxy();
            // El destino y los tiempos del traslado no dependen del efecto.
            if (proxy && source && source.sprite)
                teleport = new BattleTeleportVisual(proxy, source, profile);
            yield return TeleportPhase(profile.vanishSeconds, false);
            if (profile.invisibleSeconds > 0) yield return new WaitForSeconds(profile.invisibleSeconds);
            if (!actor || !BattleApproachPlanner.CanLand(actor, landing, obstacles, landingShape) ||
                !FinishJump(landing))
            {
                StopRoutePresentation();
                yield break;
            }
            traveled.Add(PositionOf(actor));
            yield return TeleportPhase(profile.appearSeconds, true);
            routeCompleted = actor != null;
            StopRoutePresentation();
            yield break;
        }
        usingJumpAnimator = !glide && actor.PlayJumpAnimation(facing, duration);
        // CharacterLevitation conserva la oscilación y la sombra en ambos trayectos.
        if (!glide) BeginProxy();
        float elapsed = 0f;
        var wait = new WaitForFixedUpdate();
        while (actor != null && elapsed < duration)
        {
            yield return wait;
            if (actor == null) break;
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetJumpPosition(Vector2.Lerp(start, landing, glide ? Mathf.SmoothStep(0f, 1f, t) : t));
            if (lookTarget != null)
            {
                Vector2 look = PositionOf(lookTarget) - PositionOf(actor);
                if (usingJumpAnimator) actor.UpdateJumpFacing(look);
                else if (look.sqrMagnitude > .001f) actor.UpdateAnimations(look.normalized * .5f);
            }
            else if (!usingJumpAnimator) actor.UpdateAnimations(facing.normalized * .5f);
            if (glide) continue;
            jumpHeight = Mathf.Sin(t * Mathf.PI) * Mathf.Max(0f, actor.characterData.battleJumpHeight);
            SyncProxy();
        }
        if (actor == null || !BattleApproachPlanner.CanLand(actor, landing, obstacles, landingShape))
        { StopRoutePresentation(); yield break; }
        if (!FinishJump(landing)) { StopRoutePresentation(); yield break; }
        traveled.Add(PositionOf(actor));
        routeCompleted = true;
        StopRoutePresentation();
    }

    private IEnumerator TeleportPhase(float duration, bool appearing)
    {
        duration = Mathf.Max(.05f, duration);
        for (float time = 0; actor && time < duration; time += Time.deltaTime)
        {
            teleport?.Render(appearing ? 1f - time / duration : time / duration);
            yield return null;
        }
        teleport?.Render(appearing ? 0f : 1f);
    }

    private void SetJumpPosition(Vector2 position)
    {
        if (actor == null) return;
        if (actor.CurrentType == CharacterType.Player && actor.rb != null) actor.rb.position = position;
        else
        {
            Vector3 p = actor.transform.position;
            actor.transform.position = new Vector3(position.x, position.y, p.z);
        }
    }

    private bool FinishJump(Vector2 destination)
    {
        if (!jumpInFlight) return true;
        if (jumpAgent != null && jumpAgent.isActiveAndEnabled)
        {
            if (!jumpAgent.Warp(new Vector3(destination.x, destination.y, actor != null ? actor.transform.position.z : 0f)))
                return false;
            jumpAgent.updatePosition = jumpAgentUpdatePosition;
            if (jumpAgent.isOnNavMesh) jumpAgent.isStopped = jumpAgentStopped;
        }
        SetJumpPosition(destination);
        foreach (var collider in jumpColliders) if (collider != null) collider.enabled = true;
        jumpColliders.Clear();
        if (actor != null) CharacterBodyCollisions.RestoreIgnoredPairs(actor);
        jumpAgent = null;
        jumpInFlight = false;
        return true;
    }

    private void StopRoutePresentation()
    {
        if (jumpInFlight && !FinishJump(jumpStart))
        {
            // Si la malla cambió durante el salto, restaura igualmente los componentes.
            if (jumpAgent != null && jumpAgent.isActiveAndEnabled) jumpAgent.updatePosition = jumpAgentUpdatePosition;
            SetJumpPosition(jumpStart);
            foreach (var collider in jumpColliders) if (collider != null) collider.enabled = true;
            jumpColliders.Clear();
            if (actor != null) CharacterBodyCollisions.RestoreIgnoredPairs(actor);
            jumpAgent = null;
            jumpInFlight = false;
        }
        if (usingJumpAnimator && actor != null) actor.StopActionAnimation();
        usingJumpAnimator = false;
        StopActorMovement();
        EndProxy();
    }

    private IEnumerator ReturnHome(List<Vector2> traveled, LayerMask obstacles, bool jump, BaseCharacter target)
    {
        if (actor == null || traveled.Count < 2) yield break;
        var reverse = new List<Vector2>(traveled);
        reverse.Reverse();
        reverse[0] = PositionOf(actor);
        if (jump)
        {
            if (!BattleApproachPlanner.TryReturnPosition(actor, reverse[reverse.Count - 1], obstacles, out var landing))
            {
                Debug.LogWarning("No hay una posición de regreso libre para " + actor.name);
                yield break;
            }
            reverse[reverse.Count - 1] = landing;
        }
        yield return MoveRoute(reverse, obstacles, jump, new List<Vector2>(), jump ? target : null);
        // La ocupación puede cambiar mientras el personaje está en el aire.
        if (!routeCompleted && jump && actor != null &&
            BattleApproachPlanner.TryReturnPosition(actor, reverse[reverse.Count - 1], obstacles, out var retry))
        {
            reverse[0] = PositionOf(actor);
            reverse[reverse.Count - 1] = retry;
            yield return MoveRoute(reverse, obstacles, true, new List<Vector2>(), target);
        }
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

    private IEnumerator AnimateProgress(float duration, float from, float to, Action<float> onProgress = null,
        CharacterAnimator syncedAnimator = null, float launchAt = -1f, float release = 0f)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            onProgress?.Invoke(t);
            progress = Mathf.Lerp(from, to, t);
            if (launchAt >= 0f)
                progress = t < launchAt ? Mathf.Lerp(from, release, t / launchAt)
                    : Mathf.Lerp(release, to, Mathf.InverseLerp(launchAt, 1f, t));
            if (syncedAnimator) syncedAnimator.SampleAction(progress);
            SyncProxy();
            yield return null;
        }
    }

    // El clip personalizado y el Animator tienen prioridad sobre la presentación genérica.
    private void BeginActionVisual(bool casting, Vector2 facing, float duration, AnimationClip custom = null)
    {
        usingActorAnimator = !custom && actor.PlayActionAnimation(casting, facing, duration);
        if (usingActorAnimator) return;
        var profile = actor.characterData.battleVisuals;
        var clip = custom ? custom : profile ? profile.ActionClip(casting, facing) : null;
        progress = 0;
        if (clip) sampler = new BattleSpriteSampler(clip);
        else
        {
            var settings = actor.characterData.visualFallbacks;
            if (settings == null || !settings.enabled) return;
            fallback = settings;
            actionFacing = facing.normalized;
            fallbackCast = casting;
        }
        BeginProxy();
        if (proxy && fallback != null && casting)
        {
            var material = Resources.Load<Material>("Shaders/BattleSpriteFlash");
            if (!material) return;
            castGlow = new GameObject("Cast glow", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            castGlow.transform.SetParent(proxy.transform, false);
            castGlow.gameObject.layer = proxy.gameObject.layer;
            castGlow.sharedMaterial = material;
            castGlow.sortingLayerID = proxy.sortingLayerID;
            castGlow.sortingOrder = proxy.sortingOrder + 1;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_FlashColor", fallback.castTint);
            properties.SetFloat("_FlashAmount", 1);
            castGlow.SetPropertyBlock(properties);
        }
    }

    private void BeginProxy()
    {
        if (actor == null || proxy != null) return;
        source = actor.GetComponentInChildren<SpriteRenderer>();
        if (!source || !source.sprite) { source = null; return; }
        BattleSpriteVisibility.Hide(source);
        var go = new GameObject("Battle visual", typeof(SpriteRenderer));
        go.transform.SetParent(source.transform, false);
        proxy = go.GetComponent<SpriteRenderer>();
        go.layer = source.gameObject.layer;
        proxy.sortingLayerID = source.sortingLayerID;
        proxy.sortingOrder = source.sortingOrder;
        proxy.sharedMaterial = source.sharedMaterial;
        SyncProxy();
    }

    private void LateUpdate() => SyncProxy();

    private void SyncProxy()
    {
        if (teleport != null) return;
        if (source == null || proxy == null) return;
        proxy.sprite = sampler != null ? sampler.Sample(progress, source.sprite) : source.sprite;
        proxy.color = source.color;
        proxy.flipX = source.flipX;
        proxy.flipY = source.flipY;
        proxy.transform.position = source.transform.position + CharacterLevitation.Offset(source) + Vector3.up * jumpHeight;
        fallback?.DrawAction(proxy, actionFacing, fallbackCast, progress, castGlow);
    }

    private void EndProxy()
    {
        teleport?.Dispose();
        teleport = null;
        BattleSpriteVisibility.Release(source);
        if (proxy != null) Destroy(proxy.gameObject);
        source = proxy = null;
        sampler?.Dispose();
        sampler = null;
        fallback = null;
        castGlow = null;
        jumpHeight = 0f;
    }

    public void ShowParry(BaseCharacter target, BaseCharacter attacker, BattleParryVisualSettings settings)
    {
        if (target == null) return;
        var go = new GameObject("Parry impact");
        go.transform.SetParent(transform, false);
        go.AddComponent<BattleParryVisual>().Initialize(target, attacker, settings);
    }

    public void ShowImpact(BaseCharacter target, BattleEffect effect, float amount, bool defeated, Vector2 facing, bool reaction = true, bool periodic = false, BattleHitReaction hitReaction = BattleHitReaction.Standard)
    {
        if (target == null) return;
        var go = new GameObject("Battle feedback");
        go.transform.SetParent(transform, false);
        go.AddComponent<BattleImpactVisual>().Initialize(target, effect, amount, defeated, facing, reaction, false, periodic, null, GetComponent<BattleManager>()?.ImpactSettings, hitReaction);
    }

    public void ShowCast(BaseCharacter caster, BattleEffect effect, Vector3? visualPosition = null)
    {
        if (caster == null) return;
        var go = new GameObject("Battle cast");
        go.transform.SetParent(transform, false);
        go.AddComponent<BattleImpactVisual>().Initialize(caster, effect, 0, false, Vector2.down, false, true, false, visualPosition, GetComponent<BattleManager>()?.ImpactSettings);
    }

    public void ShowNotice(BaseCharacter target, string label)
    {
        if (target == null) return;
        var go = new GameObject("Battle notice");
        go.transform.SetParent(transform, false);
        go.AddComponent<BattleImpactVisual>().Initialize(target, BattleEffect.Stun, 0, false, Vector2.down, false,
            false, false, target.transform.position + Vector3.up * .9f, GetComponent<BattleManager>()?.ImpactSettings, BattleHitReaction.Standard, label);
    }

    public void StopPresentation()
    {
        StopRoutePresentation();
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

    public static bool OnlyLevitation(SpriteRenderer sprite) =>
        hidden.TryGetValue(sprite, out var entry) && entry.Owners == 1 && !entry.OriginallyHidden &&
        sprite.TryGetComponent<CharacterLevitation>(out var lift) && lift.HidingSource;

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
