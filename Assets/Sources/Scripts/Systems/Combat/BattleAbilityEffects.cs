using System.Collections.Generic;
using UnityEngine;
using Delivery = BattleAbilityVisualProfile.Delivery;

[System.Serializable]
internal sealed class BattleVisualPriorities
{
    public bool enabled = true;
    [Tooltip("Opacidad de los estados durante la llegada y el impacto del hechizo.")]
    [Range(0, 1)] public float duringImpact = .18f;
    [Tooltip("Opacidad de los demás estados durante un pulso de daño.")]
    [Range(0, 1)] public float duringPulse = .4f;
    [Range(0, 1)] public float impactStartProgress = .78f;
    [Min(0)] public float impactSeconds = .32f;
    [Min(0)] public float pulseSeconds = .28f;
    [Min(0)] public float fadeSeconds = .1f;
    [Min(0)] public float recoverySeconds = .22f;
}

// Sólo presentación. Preparación y llegada avanzan con el mismo progreso que el parry.
internal sealed class BattleAbilityEffects
{
    private sealed class Flight
    {
        public BaseCharacter target;
        public Transform root;
        public SpriteRenderer[] segments;
        public ShadowLightning lightning;
        public PoisonVisual poison;
    }

    private sealed class Aura
    {
        public BattleParticipant actor;
        public BattleEffect effect;
        public BaseCharacter target;
        public BattleAbilityVisualProfile profile;
        public Transform visual;
        public SlowClockVisual clock;
        public SpriteRenderer sprite;
        public float impactUntil, pulseUntil;
        public PoisonVisual poison;
    }

    private static Sprite pixel;
    private readonly List<Flight> flights = new List<Flight>();
    private readonly List<Aura> auras = new List<Aura>();
    private readonly Transform parent;
    private Transform container, cast;
    private BaseCharacter caster;
    private BattleAbilityVisualProfile current;
    private Vector3 origin;
    private int noiseFrame;

    private readonly BattleVisualPriorities priorities;

    public BattleAbilityEffects(Transform parent, BattleVisualPriorities priorities)
    {
        this.parent = parent;
        this.priorities = priorities;
    }

    private void FocusImpact(BaseCharacter target, float seconds)
    {
        foreach (var aura in auras)
            if (aura.target == target)
                aura.impactUntil = Mathf.Max(aura.impactUntil, Time.time + seconds);
    }

    private void UpdateOpacity(Aura aura)
    {
        if (!aura.sprite) return;
        float opacity = 1f;
        if (priorities.enabled)
        {
            if (Time.time <= aura.impactUntil) opacity = priorities.duringImpact;
            else if (Time.time < aura.pulseUntil) opacity = priorities.duringPulse;
        }
        var color = aura.sprite.color;
        float duration = opacity < color.a ? priorities.fadeSeconds : priorities.recoverySeconds;
        color.a = duration > 0 ? Mathf.MoveTowards(color.a, opacity, Time.deltaTime / duration) : opacity;
        aura.sprite.color = color;
    }

    private Transform Spawn(GameObject prefab, string label, Vector3 position, float scale)
    {
        if (!container)
        {
            container = new GameObject("Ability FX").transform;
            container.SetParent(parent, false);
        }
        var go = prefab ? Object.Instantiate(prefab, container) : new GameObject(label);
        if (!prefab) go.transform.SetParent(container, false);
        go.transform.position = position;
        go.transform.localScale *= scale;
        return go.transform;
    }

    private static SpriteRenderer Pixel(Transform root, BaseCharacter view)
    {
        if (!pixel) pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
        var r = new GameObject("Pixel", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        r.transform.SetParent(root, false);
        r.sprite = pixel;
        if (view.TryGetComponent<SpriteRenderer>(out var source))
        {
            r.sortingLayerID = source.sortingLayerID;
            r.sortingOrder = source.sortingOrder + 5;
        }
        return r;
    }

    public void Begin(BattleAbilityVisualProfile profile, BaseCharacter source,
        IReadOnlyList<BattleParticipant> targets, Dictionary<BattleParticipant, BaseCharacter> views)
    {
        StopCast();
        if (!profile || !source) return;
        current = profile;
        caster = source;
        float side = 1;
        foreach (var participant in targets)
        {
            if (!views.TryGetValue(participant, out var target) || !target) continue;
            if (flights.Count == 0) side = Mathf.Sign(target.transform.position.x - source.transform.position.x);
            flights.Add(new Flight { target = target });
        }
        var visuals = source.characterData.battleVisuals;
        Vector2 offset = profile.castOffset + (visuals ? visuals.castOriginOffset : Vector2.zero);
        origin = source.transform.position + new Vector3(side * offset.x, offset.y);
        if (profile.castPrefab) cast = Spawn(profile.castPrefab, "Cast", origin, profile.effectScale);
        if (profile.UsesLightning)
        {
            foreach (var f in flights)
            {
                f.root = Spawn(null, "Shadow lightning", origin, 1);
                f.lightning = f.root.gameObject.AddComponent<ShadowLightning>();
                f.lightning.Initialize(profile, origin, f.target, f == flights[0]);
            }
        }
        else if (profile.UsesPoisonProjectile)
        {
            foreach (var f in flights)
            {
                f.root = Spawn(null, "Veneno · esfera", origin, profile.effectScale);
                f.poison = f.root.gameObject.AddComponent<PoisonVisual>();
                f.poison.Initialize(profile, source, false);
            }
        }
        Advance(0);
    }

    public void Advance(float progress)
    {
        if (!current || !caster) return;
        if (progress >= priorities.impactStartProgress)
            foreach (var flight in flights) FocusImpact(flight.target, 0);
        if (current.UsesLightning)
        {
            foreach (var f in flights) if (f.lightning) f.lightning.Draw(progress);
            return;
        }
        if (current.UsesPoisonProjectile)
        {
            foreach (var f in flights)
                if (f.poison && f.target)
                    f.poison.Fly(origin, f.target.transform.position + (Vector3)current.targetOffset, progress);
            return;
        }
        if (current.reverseClock && !current.deliveryPrefab && current.delivery == Delivery.Direct) return;
        if (progress < current.launchAt) return;
        float t = Mathf.InverseLerp(current.launchAt, 1, progress);
        var type = current.delivery;
        bool beam = type == Delivery.VerticalBeam || type == Delivery.HorizontalBeam;
        noiseFrame = Mathf.FloorToInt(t * 6);
        foreach (var flight in flights)
        {
            if (!flight.target) continue;
            Vector3 end = flight.target.transform.position + (Vector3)current.targetOffset;
            Vector3 start = type == Delivery.VerticalBeam ? end + Vector3.up * current.beamHeight : origin;
            Vector3 head = type == Delivery.Direct ? end : Vector3.Lerp(start, end, t);
            if (type == Delivery.Projectile) head += Vector3.up * (4 * t * (1 - t) * current.arcHeight);
            if (!flight.root)
            {
                flight.root = Spawn(current.deliveryPrefab, "Delivery " + type, head, current.effectScale);
                if (!current.deliveryPrefab)
                {
                    int count = beam ? 12 : 1;
                    flight.segments = new SpriteRenderer[count];
                    for (int i = 0; i < count; i++) flight.segments[i] = Pixel(flight.root, flight.target);
                }
            }
            flight.root.position = head;
            if (flight.segments == null) continue;
            if (!beam)
            {
                var core = flight.segments[0];
                core.color = Color.Lerp(current.primaryColor, current.secondaryColor, t * .5f);
                core.transform.localScale = Vector3.one * (.16f + .12f * t);
                core.transform.localRotation = Quaternion.Euler(0, 0, 45);
                continue;
            }
            Vector3 normal = Vector3.Cross(Vector3.forward, head - start).normalized;
            Vector3 prev = start;
            for (int i = 0; i < flight.segments.Length; i++)
            {
                var segment = flight.segments[i];
                float u = (i + 1f) / flight.segments.Length;
                Vector3 point = Vector3.Lerp(start, head, u);
                if (u < 1) point += normal * (Mathf.Sin(i * 73 + noiseFrame * 13) * .14f * t);
                var delta = point - prev;
                segment.transform.position = (point + prev) * .5f;
                segment.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                segment.transform.localScale = new Vector3(delta.magnitude / current.effectScale + .025f, current.beamWidth, 1);
                segment.color = Color.Lerp(current.primaryColor, current.secondaryColor, u * .8f);
                prev = point;
            }
        }
    }

    public void StopCast(bool landed = false)
    {
        if (cast) Object.Destroy(cast.gameObject);
        foreach (var f in flights)
        {
            if (landed && f.lightning) f.lightning.Discharge();
            else if (f.root) Object.Destroy(f.root.gameObject);
        }
        flights.Clear();
        current = null;
        caster = null;
        cast = null;
    }

    private void Burst(BattleAbilityVisualProfile profile, BaseCharacter target, GameObject prefab)
    {
        if (!prefab && profile.particleCount <= 0) return;
        var root = Spawn(prefab, "Spell burst", target.transform.position + (Vector3)profile.targetOffset, profile.effectScale);
        if (!prefab) root.gameObject.AddComponent<SpellBurst>().Initialize(profile, target);
        Object.Destroy(root.gameObject, profile.burstSeconds);
    }

    public void Impact(BattleAbilityVisualProfile profile, BattleParticipant actor, BaseCharacter target, BattleEffect effect)
    {
        if (profile) FocusImpact(target, priorities.impactSeconds);
        bool cloud = profile && profile.poisonCloud && effect == BattleEffect.Poison && !profile.persistentPrefab;
        bool clock = profile && profile.reverseClock && effect == BattleEffect.Slow && !profile.persistentPrefab;
        if (profile && ((!profile.UsesLightning && !cloud && !clock) || profile.impactPrefab)) Burst(profile, target, profile.impactPrefab);
        if (!BattleStatusRules.IsStatus(effect)) return;
        RemoveAura(actor, effect);
        if (!profile || !actor.HasStatus(effect) || actor.IsDefeated) return;
        var aura = new Aura { actor = actor, target = target, effect = effect, profile = profile };
        if (profile.persistentPrefab)
            aura.visual = Spawn(profile.persistentPrefab, "Status", target.transform.position + (Vector3)profile.targetOffset, profile.effectScale);
        else if (cloud)
        {
            aura.visual = Spawn(null, "Veneno · nube", target.transform.position + (Vector3)profile.targetOffset, profile.effectScale);
            aura.poison = aura.visual.gameObject.AddComponent<PoisonVisual>();
            aura.poison.Initialize(profile, target, true);
        }
        else if (clock)
        {
            aura.visual = Spawn(null, "Slow clock", target.transform.position + (Vector3)profile.targetOffset, profile.effectScale);
            aura.clock = aura.visual.gameObject.AddComponent<SlowClockVisual>();
            aura.clock.Initialize(profile, target);
        }
        // Sólo los sprites generados aquí tienen un alfa base fijo. Los prefabs controlan su propio color.
        if (cloud || clock) aura.sprite = aura.visual.GetComponent<SpriteRenderer>();
        auras.Add(aura);
    }

    private void RemoveAura(BattleParticipant actor, BattleEffect effect)
    {
        for (int i = auras.Count - 1; i >= 0; i--)
        {
            var a = auras[i];
            if (a.actor != actor || a.effect != effect) continue;
            if (a.visual) Object.Destroy(a.visual.gameObject);
            auras.RemoveAt(i);
        }
    }

    public void Tick(BattleParticipant actor, BattleEffect effect)
    {
        foreach (var a in auras)
        {
            if (a.actor != actor || !a.target) continue;
            if (a.effect != effect)
            {
                a.pulseUntil = Time.time + priorities.pulseSeconds;
                continue;
            }
            a.pulseUntil = 0;
            if (a.poison && !a.profile.tickPrefab) a.poison.Pulse();
            else Burst(a.profile, a.target, a.profile.tickPrefab);
        }
    }

    public void Refresh()
    {
        for (int i = auras.Count - 1; i >= 0; i--)
        {
            var a = auras[i];
            UpdateOpacity(a);
            if (a.target && !a.actor.IsDefeated && a.actor.HasStatus(a.effect))
            {
                if (a.visual) a.visual.position = a.target.transform.position + (Vector3)a.profile.targetOffset;
                continue;
            }
            if (a.target && !a.actor.IsDefeated && a.profile.endPrefab) Burst(a.profile, a.target, a.profile.endPrefab);
            if (a.poison && a.target && !a.actor.IsDefeated)
            {
                a.poison.Fade();
                a.visual = null;
            }
            if (a.clock && a.target && !a.actor.IsDefeated)
            {
                a.clock.Fade();
                a.visual = null;
            }
            RemoveAura(a.actor, a.effect);
        }
    }

    public void Clear()
    {
        StopCast();
        auras.Clear();
        if (container) Object.Destroy(container.gameObject);
        container = null;
    }

    internal sealed class SpellBurst : MonoBehaviour
    {
        private SpriteRenderer[] dots;
        private float duration, elapsed;

        public void Initialize(BattleAbilityVisualProfile profile, BaseCharacter target)
        {
            duration = profile.burstSeconds;
            dots = new SpriteRenderer[profile.particleCount];
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = Pixel(transform, target);
                dots[i].color = i % 3 == 0 ? profile.secondaryColor : profile.primaryColor;
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            for (int i = 0; i < dots.Length; i++)
            {
                float angle = i * 2.4f;
                dots[i].transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (t * (.6f + .2f * (i % 4)));
                dots[i].transform.localScale = Vector3.one * (.1f * (1 - t));
            }
        }
    }
}
