using UnityEngine;

// Sigue la representación elevada después de CharacterLevitation.
[DefaultExecutionOrder(950), DisallowMultipleComponent, RequireComponent(typeof(BattleForm))]
public sealed class BattleFloatingEyes : MonoBehaviour
{
    public enum Pattern { Float, Focus, Volley, Embers, Shield }
    [System.Serializable]
    public struct Spell
    {
        public BattleAbility ability;
        public Pattern pattern;
        public Color tint;
    }

    [SerializeField] private Sprite idle;
    [SerializeField, Tooltip("Material de los ojos y de las auras sin material específico de habilidad.")]
    private Material magicMaterial;
    [SerializeField] private Sprite[] summonLeft, summonRight, shield;
    [SerializeField] private Spell[] spells;
    [SerializeField, Min(1)] private float radiusPixels = 28;
    [SerializeField] private float heightPixels = 33;
    [SerializeField, Min(0)] private float bobPixels = 2;
    [SerializeField, Min(.1f)] private float floatPeriod = 2;
    [SerializeField, Min(.1f)] private float orbitPeriod = 1.45f;
    [SerializeField, Min(.01f)] private float summonSeconds = .42f;

    private BattleForm form;
    private CharacterLevitation lift;
    private SpriteRenderer source;
    private readonly SpriteRenderer[] eyes = new SpriteRenderer[2];
    private readonly Vector2[] positions = new Vector2[2];
    private Spell spell;
    private Transform target;
    private float age, charge, release, orbit;
    private bool casting;
    private float progress, launchAt;
    private SpriteRenderer[] ring;
    private readonly SpriteRenderer[] halos = new SpriteRenderer[2];
    private SpriteRenderer barrier;
    private float shieldTime, shatter;
    private bool shieldUp;
    private Color shieldColor;
    private Vector3 focus;
    internal bool Focusing => casting && spell.pattern == Pattern.Focus;
    internal Vector3 Focus => focus;
    internal Vector3 BodyCenter => transform.TransformPoint(Vector3.up *
        (heightPixels / (idle ? idle.pixelsPerUnit : 16f))) + Vector3.up * (lift ? lift.Height : 0);
    internal Vector3 Origin(int index, Vector3 fallback) =>
        casting && eyes[index] && eyes[index].enabled ? eyes[index].transform.position : fallback;

    internal void AdvanceCast(float fraction)
    {
        if (casting) progress = fraction;
    }

    private void Awake()
    {
        form = GetComponent<BattleForm>();
        lift = GetComponent<CharacterLevitation>();
        source = GetComponent<SpriteRenderer>();
    }

    internal void BeginCast(BattleAbility ability, Transform aim)
    {
        if (!isActiveAndEnabled || !form.Active || !ability || spells == null) return;
        foreach (var entry in spells)
        {
            if (entry.ability != ability) continue;
            spell = entry;
            target = aim;
            casting = true;
            progress = 0;
            launchAt = ability.visualProfile ? ability.visualProfile.launchAt : .5f;
            Vector2 direction = (Vector2)(aim.position - transform.position);
            if (direction.sqrMagnitude < .001f) direction = Vector2.down;
            Vector2 point = Vector2.up * heightPixels + direction.normalized * 23;
            focus = transform.TransformPoint(point / (idle ? idle.pixelsPerUnit : 16)) +
                Vector3.up * (lift ? lift.Height : 0);
            charge = release = 0;
            return;
        }
    }

    internal void Impact()
    {
        if (!casting) return;
        casting = false;
        release = 1;
    }

    internal void EndCast() => casting = false;

    private void OnDisable() => HideEyes();

    private void HideEyes()
    {
        shieldUp = false;
        shieldTime = shatter = 0;
        if (barrier) barrier.enabled = false;
        foreach (var halo in halos) if (halo) halo.enabled = false;
        if (ring != null) foreach (var dot in ring) if (dot) dot.enabled = false;
        foreach (var eye in eyes) if (eye) eye.enabled = false;
        age = charge = release = orbit = 0;
        casting = false;
        spell = default;
        target = null;
    }

    private void LateUpdate()
    {
        var owner = form.Owner;
        if (!form.Active || owner == null || owner.IsDefeated || !idle || !source)
        {
            if (age > 0 || casting || (eyes[0] && eyes[0].enabled)) HideEyes();
            return;
        }
        // La guardia puede persistir después del impacto o consumirse con un golpe.
        bool broken = owner.IsBroken;
        bool guarding = !broken && spell.pattern == Pattern.Shield && (casting || owner.IsGuarding);
        if (!owner.IsGuarding && !casting && spell.pattern == Pattern.Shield)
        {
            spell = default;
            charge = release = 0;
        }
        float dt = Time.deltaTime;
        age += dt;
        charge = casting && !broken && spell.ability && spell.ability.visualProfile
            ? Mathf.SmoothStep(0, 1, progress / Mathf.Max(.01f, launchAt * .75f))
            : Mathf.MoveTowards(charge, casting && !broken ? 1 : 0, dt * 5);
        release = Mathf.MoveTowards(release, 0, dt * 4);
        orbit = guarding ? orbit + dt * Mathf.PI * 2 / orbitPeriod : 0;
        float phase = age * Mathf.PI * 2 / floatPeriod;
        float summon = Mathf.Clamp01(age / summonSeconds);
        Vector2 aim = target ? (Vector2)(target.position - transform.position) : Vector2.down;
        aim = aim.sqrMagnitude > .001f ? aim.normalized : Vector2.down;
        Vector2 normal = new Vector2(-aim.y, aim.x);
        // El proxy de lanzamiento sustituye al cuerpo, pero los ojos siguen siendo los emisores.
        bool visible = source.enabled && (casting || !source.forceRenderingOff || BattleSpriteVisibility.OnlyLevitation(source));
        float unit = 1f / idle.pixelsPerUnit;
        float rise = lift ? lift.Height / Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.y)) : 0;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1;
            if (!eyes[i])
            {
                var child = new GameObject(i == 0 ? "Eye L" : "Eye R");
                child.layer = gameObject.layer;
                child.transform.SetParent(transform, false);
                eyes[i] = child.AddComponent<SpriteRenderer>();
                if (magicMaterial) eyes[i].sharedMaterial = magicMaterial;
            }
            if (age == dt) positions[i] = new Vector2(side * 15, heightPixels + 10);
            var eye = eyes[i];
            var rest = new Vector2(side * (radiusPixels + Mathf.Cos(phase) * bobPixels * .5f),
                heightPixels + side * Mathf.Sin(phase) * bobPixels);
            Vector2 goal = rest;
            float weight = Mathf.Max(charge, release);
            if (broken) goal = new Vector2(side * radiusPixels, heightPixels * .42f);
            else if (guarding)
                goal = new Vector2(side * Mathf.Cos(orbit) * radiusPixels, heightPixels + side * Mathf.Sin(orbit) * 12);
            else if (weight > 0)
            {
                Vector2 center = Vector2.up * heightPixels;
                // Mantener cada ojo en su lado al cambiar la dirección del objetivo.
                if (normal.x < 0) normal = -normal;
                switch (spell.pattern)
                {
                    case Pattern.Focus:
                        Vector2 anchor = ((Vector2)transform.InverseTransformPoint(focus) - Vector2.up * rise) / unit;
                        goal = Vector2.Lerp(rest, anchor + normal * side * 8, weight);
                        break;
                    case Pattern.Volley:
                        goal = Vector2.Lerp(rest, center + aim * (15 + 7 * Mathf.InverseLerp(launchAt, 1, progress)) + normal * side * 17, weight);
                        break;
                    case Pattern.Embers:
                        goal = Vector2.Lerp(rest, new Vector2(side * (17 + release * 11), 55), weight);
                        break;
                }
            }
            positions[i] = Vector2.Lerp(positions[i], goal, 1 - Mathf.Exp(-dt * 21));
            Vector2 point = positions[i];
            eye.transform.localPosition = new Vector3(Mathf.Round(point.x) * unit, Mathf.Round(point.y) * unit + rise, 0);
            eye.transform.localScale = Vector3.one * (1 + .2f * release);
            eye.sprite = summon < 1 ? Frame(i == 0 ? summonLeft : summonRight, summon) :
                guarding ? Frame(shield, Mathf.Repeat(orbit / Mathf.PI, 1)) : idle;
            eye.color = broken ? new Color(.55f, .55f, .72f, .65f) :
                guarding ? Color.white : Color.Lerp(Color.white, spell.tint, weight);
            eye.sortingLayerID = source.sortingLayerID;
            eye.sortingOrder = source.sortingOrder + (guarding && point.y > heightPixels ? -1 : 1);
            eye.enabled = visible;
            DrawAura(i, eye, visible && !broken, guarding, unit);
        }
        DrawShield(visible && guarding, rise, unit);
    }

    private SpriteRenderer Effect(string label, Sprite sprite)
    {
        var child = new GameObject(label);
        child.layer = gameObject.layer;
        child.transform.SetParent(transform, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        if (magicMaterial) renderer.sharedMaterial = magicMaterial;
        renderer.sortingLayerID = source.sortingLayerID;
        return renderer;
    }

    private void DrawAura(int i, SpriteRenderer eye, bool visible, bool guarding, float unit)
    {
        float strength = guarding ? 1 : charge;
        if (!visible || strength <= 0 || !spell.ability)
        {
            if (halos[i]) halos[i].enabled = false;
            return;
        }
        if (!halos[i]) halos[i] = Effect("Eye aura", EyeSpellArt.Halo);
        var halo = halos[i];
        var profile = spell.ability.visualProfile;
        var material = profile && profile.magicMaterial ? profile.magicMaterial : magicMaterial;
        if (material && halo.sharedMaterial != material) halo.sharedMaterial = material;
        halo.enabled = true;
        halo.sortingOrder = eye.sortingOrder;
        halo.transform.localPosition = eye.transform.localPosition;
        halo.transform.localScale = Vector3.one * (unit * (24 + 2 * Mathf.Sin(age * 10)));
        var tint = guarding ? new Color(.34f, .98f, .91f) : spell.tint;
        tint.a *= strength;
        halo.color = tint;
    }

    private void DrawShield(bool guarding, float rise, float unit)
    {
        var profile = spell.ability ? spell.ability.visualProfile : null;
        bool active = guarding && profile && profile.UsesEyes &&
            profile.eyeEffect == BattleAbilityVisualProfile.EyeEffect.Aegis;
        if (!active && !shieldUp && shatter <= 0) return;
        if (!barrier)
        {
            barrier = Effect("Aegis barrier", EyeSpellArt.Bubble);
            ring = new SpriteRenderer[20];
            for (int i = 0; i < ring.Length; i++) ring[i] = Effect("Aegis spark", EyeSpellArt.Dot);
        }
        if (active)
        {
            var material = profile.magicMaterial ? profile.magicMaterial : magicMaterial;
            if (material && barrier.sharedMaterial != material)
            {
                barrier.sharedMaterial = material;
                foreach (var spark in ring) spark.sharedMaterial = material;
            }
            shieldTime = Mathf.Min(1, shieldTime + Time.deltaTime * 3);
            shieldColor = profile.primaryColor;
            shatter = 0;
        }
        else if (shieldUp)
        {
            shatter = 1;
            shieldTime = 0;
        }
        shieldUp = active;
        shatter = Mathf.Max(0, shatter - Time.deltaTime * 2.8f);
        Vector3 center = Vector3.up * (heightPixels * unit + rise);
        float scale = active ? profile.effectScale : 1;
        float radius = (36 + Mathf.Sin(age * 5)) * scale * unit;
        float expand = Mathf.SmoothStep(0, 1, shieldTime);
        barrier.enabled = active || shatter > .5f;
        barrier.sortingOrder = source.sortingOrder + 2;
        barrier.transform.localPosition = center;
        barrier.transform.localScale = Vector3.one * radius * 2.12f * (active ? expand : 1 + .15f * (1 - shatter));
        var color = Color.Lerp(shieldColor, Color.white, Mathf.Max(release, shatter));
        color.a *= active ? expand : Mathf.Clamp01(shatter * 2 - 1);
        barrier.color = color;
        for (int i = 0; i < ring.Length; i++)
        {
            var dot = ring[i];
            float intensity = active ? release : shatter;
            dot.enabled = intensity > 0;
            if (!dot.enabled) continue;
            float angle = i * 2.4f;
            float distance = active ? 1 - release : 1 + (1 - shatter) * (.18f + .1f * (i % 4));
            dot.transform.localPosition = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * distance;
            dot.transform.localScale = Vector3.one * unit * intensity * (3 + i % 3);
            dot.sortingOrder = source.sortingOrder + 3;
            dot.color = i % 3 == 0 ? Color.white : shieldColor;
        }
    }

    private Sprite Frame(Sprite[] frames, float fraction)
    {
        if (frames == null || frames.Length == 0) return idle;
        Sprite sprite = frames[Mathf.Min(frames.Length - 1, (int)(fraction * frames.Length))];
        return sprite ? sprite : idle;
    }
}
