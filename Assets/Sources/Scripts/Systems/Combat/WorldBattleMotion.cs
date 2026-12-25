using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// La presentación mueve un sprite temporal. Los cuerpos y el Animator de exploración no cambian.
public class WorldBattleMotion : MonoBehaviour
{
    private SpriteRenderer source, proxy;
    private BaseCharacter actor;
    private Vector2 facing;
    private Vector3 visualOffset;
    private BattleSpriteSampler sampler;
    private float progress;

    public IEnumerator Play(BaseCharacter attacker, BaseCharacter target, LayerMask obstacles, bool casting, Action impact,
        float windupSeconds = .22f, Action<float> windupProgress = null)
    {
        StopPresentation();
        actor = attacker;
        facing = ((Vector2)(target.transform.position - attacker.transform.position)).normalized;
        if (facing.sqrMagnitude < .01f) facing = Vector2.down;
        attacker.FaceBattleTarget(facing);
        if (attacker != target) target.FaceBattleTarget(-facing);
        source = attacker.GetComponentInChildren<SpriteRenderer>();
        var profile = attacker.characterData.battleVisuals;
        sampler = new BattleSpriteSampler(profile != null ? profile.ActionClip(casting, facing) : null);
        if (source != null)
        {
            BattleSpriteVisibility.Hide(source);
            var go = new GameObject("Battle visual", typeof(SpriteRenderer));
            go.transform.SetParent(source.transform, false);
            proxy = go.GetComponent<SpriteRenderer>();
            proxy.sortingLayerID = source.sortingLayerID;
            proxy.sortingOrder = source.sortingOrder;
            proxy.sharedMaterial = source.sharedMaterial;
        }
        float travel = attacker == target || casting ? 0 : SafeDistance(attacker, target, facing, obstacles);
        if (!casting) attacker.UpdateAnimations(facing * .5f);
        yield return Slide(facing * travel, windupSeconds, true, windupProgress);
        if (attacker == target) StopPresentation();
        impact();
        yield return Slide(facing * travel, .42f, false);
        StopPresentation();
    }

    private IEnumerator Slide(Vector2 distance, float duration, bool outward, Action<float> onProgress = null)
    {
        float elapsed = 0;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            onProgress?.Invoke(t);
            progress = outward ? t * .35f : .35f + t * .65f;
            visualOffset = distance * (outward ? Mathf.SmoothStep(0, 1, t) : 1 - Mathf.SmoothStep(0, 1, t));
            SyncVisual();
            yield return null;
        }
    }

    private void LateUpdate() => SyncVisual();

    private void SyncVisual()
    {
        if (source == null || proxy == null) return;
        proxy.sprite = sampler != null ? sampler.Sample(progress, source.sprite) : source.sprite;
        proxy.color = source.color;
        proxy.flipX = source.flipX;
        proxy.flipY = source.flipY;
        proxy.transform.position = source.transform.position + visualOffset;
    }

    public void ShowImpact(BaseCharacter target, BattleEffect effect, float amount, bool defeated, Vector2 facing, bool reaction = true, bool periodic = false)
    {
        if (target == null) return;
        var go = new GameObject("Battle feedback");
        go.transform.SetParent(transform, false);
        go.AddComponent<BattleImpactVisual>().Initialize(target, effect, amount, defeated, facing, reaction, false, periodic);
    }

    public void ShowCast(BaseCharacter caster, BattleEffect effect)
    {
        if (caster == null) return;
        var go = new GameObject("Battle cast");
        go.transform.SetParent(transform, false);
        go.AddComponent<BattleImpactVisual>().Initialize(caster, effect, 0, false, Vector2.down, false, true);
    }
    private static float SafeDistance(BaseCharacter attacker, BaseCharacter target, Vector2 direction, LayerMask mask)
    {
        if (direction.sqrMagnitude < 0.01f) return 0f;
        float distance = Mathf.Min(.7f, Mathf.Max(0f,
            Vector2.Distance(attacker.transform.position, target.transform.position) - .8f));
        Collider2D body = null;
        foreach (Collider2D collider in attacker.GetComponentsInChildren<Collider2D>())
            if (collider.enabled && !collider.isTrigger) { body = collider; break; }
        Vector2 center = body != null ? (Vector2)body.bounds.center : (Vector2)attacker.transform.position;
        float radius = Mathf.Max(.05f, attacker.characterData.characterRadius);
        if (body != null) radius = Mathf.Max(radius, Mathf.Min(body.bounds.extents.x, body.bounds.extents.y));
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(center, radius, direction, distance, mask))
            if (!hit.collider.isTrigger && !hit.transform.IsChildOf(attacker.transform) && !hit.transform.IsChildOf(target.transform))
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - .05f));

        // El desplazamiento visual también debe permanecer próximo al NavMesh.
        if (!NavMesh.SamplePosition(attacker.transform.position + (Vector3)(direction * distance), out NavMeshHit hitNav, .2f, NavMesh.AllAreas) ||
            Vector2.Distance(hitNav.position, attacker.transform.position + (Vector3)(direction * distance)) > .2f) return 0f;
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(attacker.transform.position, hitNav.position, NavMesh.AllAreas, path) ||
            path.status != NavMeshPathStatus.PathComplete || path.corners.Length > 2) return 0f;
        return distance;
    }


    public void StopPresentation()
    {
        BattleSpriteVisibility.Release(source);
        if (proxy != null) Destroy(proxy.gameObject);
        sampler?.Dispose();
        sampler = null;
        if (actor != null)
        {
            actor.UpdateAnimations(Vector2.zero);
            actor.FaceBattleTarget(facing);
        }
        source = proxy = null;
        actor = null;
        visualOffset = Vector3.zero;
        progress = 0;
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
