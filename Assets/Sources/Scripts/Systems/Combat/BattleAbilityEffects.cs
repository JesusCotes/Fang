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
        public Vector3 left, right;
        public Vector3 leftArc, rightArc;
        public int launched;
        public int stride;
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
    private BattleFloatingEyes eyes;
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

    internal static SpriteRenderer Pixel(Transform root, BaseCharacter view, Material material = null)
    {
        if (!pixel) pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
        var r = new GameObject("Pixel", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        r.transform.SetParent(root, false);
        r.sprite = pixel;
        if (material) r.sharedMaterial = material;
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
        eyes = source.GetComponent<BattleFloatingEyes>();
        if (profile.UsesLightning && eyes && eyes.Focusing) origin = eyes.Focus;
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
        if (current.UsesEyes)
        {
            if (current.eyeEffect != BattleAbilityVisualProfile.EyeEffect.Aegis)
                foreach (var f in flights)
                    if (f.target) DrawEyeSpell(f, progress);
            return;
        }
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
                    for (int i = 0; i < count; i++) flight.segments[i] = Pixel(flight.root, flight.target, current.magicMaterial);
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

    // Dos trayectorias por objetivo. Se fijan las posiciones de salida al soltar el hechizo.
    private void DrawEyeSpell(Flight f, float progress)
    {
        bool fire = current.eyeEffect == BattleAbilityVisualProfile.EyeEffect.EmberRain;
        if (!f.root)
        {
            f.root = Spawn(null, current.eyeEffect.ToString(), origin, 1);
            f.stride = Mathf.Max(7, 1 + current.trailSamples + current.trailSparks);
            f.segments = new SpriteRenderer[2 * f.stride];
            for (int k = 0; k < f.segments.Length; k++)
            {
                var r = f.segments[k] = Pixel(f.root, f.target, current.magicMaterial);
                r.sortingOrder += k % f.stride == 0 ? 2 : 1;
            }
        }
        float t = Mathf.InverseLerp(current.launchAt, 1, progress);
        Camera camera = current.adaptiveEyeArc ? Camera.main : null;
        float inset = EyeArc.Margin(current, camera);
        float charge = Mathf.SmoothStep(.15f, 1, progress / Mathf.Max(.01f, current.launchAt));
        Vector3 end = f.target.transform.position + (Vector3)current.targetOffset;
        for (int i = 0; i < 2; i++)
        {
            // Cada ojo conserva su propio punto de salida. El segundo llega al impacto del ATB.
            float delay = i * .25f;
            bool flying = progress >= current.launchAt && t >= delay;
            int bit = 1 << i;
            if ((f.launched & bit) == 0)
            {
                Vector3 eye = eyes ? eyes.Origin(i, origin) : origin;
                if (i == 0) f.left = eye; else f.right = eye;
                if (flying)
                {
                    f.launched |= bit;
                    Vector3 center = eyes ? eyes.BodyCenter : origin;
                    Vector3 arc = EyeArc.Plan(current, eye, end, center, i, camera);
                    if (i == 0) f.leftArc = arc; else f.rightArc = arc;
                }
            }
            Vector3 start = i == 0 ? f.left : f.right;
            float travel = Mathf.Max(0, (t - delay) / .75f);
            float side = i == 0 ? -1 : 1;
            Vector3 bend = i == 0 ? f.leftArc : f.rightArc;
            if (flying && current.adaptiveEyeArc)
                bend = EyeArc.Fit(camera, start, end, bend, inset);
            for (int j = 0; j < f.stride; j++)
            {
                var r = f.segments[i * f.stride + j];
                if (!flying)
                {
                    r.enabled = f == flights[0] && j > 0 && j <= 6;
                    float angle = side * progress * 10 + j * Mathf.PI / 3;
                    r.transform.position = start + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Lerp(.85f, .42f, charge);
                    r.transform.localScale = Vector3.one * (.11f * charge * current.effectScale);
                    r.color = j % 2 == 0 ? current.primaryColor : current.secondaryColor;
                    continue;
                }
                if (j >= 1 + current.trailSamples + current.trailSparks)
                {
                    r.enabled = false;
                    continue;
                }
                r.enabled = true;
                if (travel > 1 && j <= current.trailSamples)
                {
                    // Destello visual, sin un segundo evento de daño ni de parry.
                    float fade = (t - .75f) * 4;
                    float angle = j * 2.4f;
                    r.transform.position = end + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) *
                        (current.burstRadius * .75f * fade * current.effectScale);
                    r.sprite = EyeSpellArt.Dot;
                    r.transform.localScale = Vector3.one * (current.burstSize * (1 - fade) * current.effectScale);
                    r.color = j % 3 == 0 ? current.secondaryColor : current.primaryColor;
                    continue;
                }
                bool spark = j > current.trailSamples;
                float ratio = j / (float)(current.trailSamples + 1);
                float u = travel - ratio * current.trailLength;
                if (spark)
                {
                    // Cada chispa nace en un punto fijo de la curva y se desprende de ella.
                    float period = Mathf.Max(.15f, current.trailLength * 1.6f);
                    float age = Mathf.Repeat(travel / period + j * .618034f, 1);
                    u = travel - age * period;
                    if (u < 0 || u > 1) { r.enabled = false; continue; }
                    Vector3 drift = new Vector3(Mathf.Cos(j * 2.4f), Mathf.Sin(j * 2.4f) + (fire ? 1.25f : 0));
                    r.transform.position = EyeArc.Point(start, end, bend, u) +
                        drift * (age * current.sparkSpread * current.effectScale);
                    r.sprite = EyeSpellArt.Dot;
                    r.transform.localScale = Vector3.one * (current.sparkSize * current.effectScale * (1 - age * .7f));
                    Color sparkColor = Color.Lerp(current.secondaryColor, current.primaryColor, age);
                    sparkColor.a *= 1 - age * age;
                    r.color = sparkColor;
                    continue;
                }
                if (u < 0) { r.enabled = false; continue; }
                float tail = 1 - ratio;
                r.transform.position = EyeArc.Point(start, end, bend, u);
                float size = current.trailWidth * Mathf.Sqrt(tail);
                Color tint = Color.Lerp(current.primaryColor, current.secondaryColor, tail * tail * .48f);
                tint.a *= tail * current.trailOpacity;
                r.sprite = EyeSpellArt.Dot;
                if (j == 0)
                {
                    var frames = current.projectileFrames;
                    if (frames != null && frames.Length > 0 && frames[Mathf.FloorToInt(u * 10) % frames.Length])
                    {
                        r.sprite = frames[Mathf.FloorToInt(u * 10) % frames.Length];
                        size = 1;
                    }
                    else { r.sprite = EyeSpellArt.Orb; size = 1.05f; }
                    tint = Color.white;
                }
                r.color = tint;
                r.transform.localScale = Vector3.one * (size * current.effectScale);
            }
        }
    }

    public void StopCast(bool landed = false)
    {
        if (cast) Object.Destroy(cast.gameObject);
        foreach (var f in flights)
        {
            if (landed && f.lightning) f.lightning.Discharge();
            else if (landed && f.root && f.stride > 0 && current && current.trailFadeSeconds > 0)
            {
                f.segments[0].enabled = f.segments[f.stride].enabled = false;
                f.root.gameObject.AddComponent<TrailFade>().Begin(f.segments, current.trailFadeSeconds);
            }
            else if (f.root) Object.Destroy(f.root.gameObject);
        }
        flights.Clear();
        current = null;
        caster = null;
        eyes = null;
        cast = null;
    }

    private void Burst(BattleAbilityVisualProfile profile, BaseCharacter target, GameObject prefab)
    {
        if (!prefab && profile.particleCount <= 0 && !(profile.impactFrames?.Length > 0)) return;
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

    internal sealed class TrailFade : MonoBehaviour
    {
        private SpriteRenderer[] dots;
        private float remaining;

        internal void Begin(SpriteRenderer[] renderers, float duration)
        {
            dots = renderers;
            remaining = duration;
        }

        private void Update()
        {
            float amount = Mathf.Clamp01(Time.deltaTime / remaining);
            remaining -= Time.deltaTime;
            if (remaining <= 0) { Destroy(gameObject); return; }
            foreach (var dot in dots)
            {
                if (!dot.enabled) continue;
                Color color = dot.color;
                color.a *= 1 - amount;
                dot.color = color;
                dot.transform.localScale *= 1 - amount;
            }
        }
    }

    internal sealed class SpellBurst : MonoBehaviour
    {
        private bool eyeSpell;
        private float radius, size;
        private bool embers;
        private SpriteRenderer flash;
        private Sprite[] frames;
        private SpriteRenderer[] dots;
        private float duration, elapsed;

        public void Initialize(BattleAbilityVisualProfile profile, BaseCharacter target)
        {
            duration = profile.burstSeconds;
            eyeSpell = profile.UsesEyes;
            radius = profile.burstRadius;
            size = profile.burstSize;
            embers = profile.eyeEffect == BattleAbilityVisualProfile.EyeEffect.EmberRain;
            frames = profile.impactFrames;
            if (frames != null && frames.Length > 0)
            {
                flash = Pixel(transform, target, profile.magicMaterial);
                flash.sprite = frames[0];
            }
            dots = new SpriteRenderer[profile.particleCount];
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = Pixel(transform, target, profile.magicMaterial);
                if (eyeSpell) dots[i].sprite = EyeSpellArt.Dot;
                dots[i].color = i % 3 == 0 ? profile.secondaryColor : profile.primaryColor;
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (flash) flash.sprite = frames[Mathf.Min(frames.Length - 1, (int)(t * frames.Length))];
            for (int i = 0; i < dots.Length; i++)
            {
                float angle = i * 2.4f;
                if (eyeSpell)
                {
                    float spread = 1 - Mathf.Pow(1 - t, 3);
                    Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                    dots[i].transform.localPosition = radial * (radius * spread * (.55f + .15f * (i % 4))) +
                        (embers ? Vector3.up * (.55f * t * t) : Vector3.zero);
                    dots[i].transform.localScale = Vector3.one * (size * (1 - t * t));
                    continue;
                }
                dots[i].transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (t * (.6f + .2f * (i % 4)));
                dots[i].transform.localScale = Vector3.one * (.1f * (1 - t));
            }
        }
    }
}

internal static class EyeArc
{
    internal static float Margin(BattleAbilityVisualProfile profile, Camera camera)
    {
        if (!camera || !camera.orthographic) return profile.screenInset;
        // Las brasas ascienden además de dispersarse. Reservar también el grosor del efecto.
        bool fire = profile.eyeEffect == BattleAbilityVisualProfile.EyeEffect.EmberRain;
        float reach = profile.trailSparks > 0 ?
            profile.sparkSpread * (fire ? 2.25f : 1f) + profile.sparkSize * .5f : 0;
        reach = Mathf.Max(.53f, Mathf.Max(reach, profile.trailWidth * .5f)) * profile.effectScale;
        float span = 2 * camera.orthographicSize * Mathf.Min(1, camera.aspect);
        return Mathf.Clamp(reach / span + .012f, profile.screenInset, .45f);
    }

    internal static Vector3 Point(Vector3 start, Vector3 end, Vector3 bend, float t) =>
        Vector3.Lerp(start, end, t) + bend * (4 * t * (1 - t));

    internal static Vector3 Plan(BattleAbilityVisualProfile profile, Vector3 start, Vector3 end,
        Vector3 center, int index, Camera camera)
    {
        float side = index == 0 ? -1 : 1;
        bool fire = profile.eyeEffect == BattleAbilityVisualProfile.EyeEffect.EmberRain;
        Vector3 normal = Vector3.Cross(Vector3.forward, end - start).normalized;
        if (normal.y < 0) normal = -normal;
        float height = fire ? profile.beamHeight * (1 - index * .2f) : profile.arcHeight;
        if (!profile.adaptiveEyeArc) return (fire ? Vector3.up : normal * side) * height;

        float distance = Vector2.Distance(start, end);
        float amount = Mathf.Clamp01(distance / Mathf.Max(.1f, profile.fullArcDistance));
        float arc = height * amount;
        Vector2 offset = start - center;
        // Usar el lado real del ojo también al disparar hacia arriba o hacia abajo.
        if (Vector2.Dot(normal, offset) < 0) normal = -normal;
        Vector3 desired = fire ? Vector3.up * arc : normal * arc;
        float inset = Margin(profile, camera);
        Vector3 best = Fit(camera, start, end, desired, inset);
        float radius = profile.casterClearance;
        if (radius <= 0 || distance < .01f) return best;
        float startGap = offset.magnitude;
        float endGap = Vector2.Distance(end, center);
        float score = Clearance(best);
        if (score >= radius) return best;

        // Buscar un desvío corto por el exterior. No mover el punto de impacto.
        Vector3 outward = offset.normalized;
        Vector3 lateral = Vector3.right * side;
        float step = Mathf.Min(distance * .6f, radius * 1.5f);
        for (int n = 1; n <= 3 && score < radius; n++)
        {
            float extra = step * n / 3;
            Try(desired + (fire ? lateral : normal) * extra);
            Try(desired + outward * extra);
        }
        return best;

        float Clearance(Vector3 curve)
        {
            float result = radius;
            for (int j = 1; j < 16; j++)
            {
                float t = j / 16f;
                float gap = Vector2.Distance(Point(start, end, curve, t), center);
                // Con destinos dentro del radio, permitir el contacto al final del vuelo.
                float required = Mathf.Min(radius, Mathf.Min(Mathf.Lerp(startGap, radius, t * 4),
                    Mathf.Lerp(endGap, radius, (1 - t) * 4)));
                result = Mathf.Min(result, gap + radius - required);
            }
            return result;
        }

        void Try(Vector3 candidate)
        {
            Vector3 bounded = Fit(camera, start, end, candidate, inset);
            float value = Clearance(bounded);
            if (value <= score + .001f) return;
            best = bounded;
            score = value;
        }
    }

    // Para una parábola, el límite exacto del desplazamiento central hacia un borde
    // a distancias a y b de los extremos es (sqrt(a) + sqrt(b))² / 4.
    private static float Limit(float a, float b)
    {
        float sum = Mathf.Sqrt(Mathf.Max(0, a)) + Mathf.Sqrt(Mathf.Max(0, b));
        return .25f * sum * sum;
    }

    internal static Vector3 Fit(Camera camera, Vector3 start, Vector3 end, Vector3 bend, float inset)
    {
        if (!camera || !camera.orthographic) return bend;
        Vector3 a = camera.WorldToViewportPoint(start);
        Vector3 b = camera.WorldToViewportPoint(end);
        Vector3 v = camera.WorldToViewportPoint(start + bend) - a;
        float high = 1 - inset;
        v.x = Mathf.Clamp(v.x, -Limit(a.x - inset, b.x - inset), Limit(high - a.x, high - b.x));
        v.y = Mathf.Clamp(v.y, -Limit(a.y - inset, b.y - inset), Limit(high - a.y, high - b.y));
        return camera.ViewportToWorldPoint(a + v) - start;
    }
}

// Texturas compartidas de un píxel por muestra. Los tamaños se aplican en el renderer.
internal static class EyeSpellArt
{
    internal static readonly Sprite Dot = Make(10, r => r < .82f ? Color.white : Color.clear);
    internal static readonly Sprite Halo = Make(24, r => new Color(1, 1, 1,
        Mathf.Abs(r - .72f) < .05f ? .98f : .32f * Mathf.Clamp01(1 - Mathf.Abs(r - .72f) * 4)));
    internal static readonly Sprite Bubble = Make(76, r => new Color(1, 1, 1,
        Mathf.Abs(r - .94f) < .016f ? 1 : Mathf.Abs(r - .88f) < .013f ? .48f :
        r < .94f ? .08f + .18f * Mathf.Pow(r, 6) : 0));
    internal static readonly Sprite Orb = Make(17, r => r < .2f ? Color.white :
        r < .5f ? new Color(.82f, .55f, 1) : r < .73f ? new Color(.51f, .2f, .85f) :
        new Color(.64f, .32f, 1, .65f * Mathf.Clamp01((1 - r) * 4)), true);

    private static Sprite Make(int size, System.Func<float, Color> color, bool spark = false)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float r = new Vector2(x + .5f - size * .5f, y + .5f - size * .5f).magnitude * 2 / size;
            texture.SetPixel(x, y, spark && r < .5f && (x == size / 2 || y == size / 2) ? Color.white : color(r));
        }
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
