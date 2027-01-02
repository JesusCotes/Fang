using UnityEngine;

[System.Serializable]
public class BattleImpactSettings
{
    public Material flashMaterial;
    public Color damageTint = new Color(1f, .13f, .08f);
    public Color electricTint = new Color(.35f, .8f, 1f);
    public Color sparkColor = new Color(1f, .19f, .12f);
    public Color flashColor = new Color(1f, .94f, .75f);
    public Color damageNumberColor = new Color(1f, .82f, .65f);
    [Min(.05f)] public float duration = .58f;
    [Min(.01f)] public float tintDuration = .23f;
    [Min(.03f)] public float hurtAnimationDuration = .14f;
    [Min(0f)] public float hitRecoilDistance = .12f;
    [Min(0f)] public float electricRecoilDistance = .035f;
    [Min(.05f)] public float electricAnimationDuration = .48f;
    [Range(1, 8)] public int electricRepetitions = 3;
    [Range(0f, 1f)] public float tintIntensity = 1f;
    [Range(0f, 1f)] public float flashWhiteness = .65f;
}

// Efecto temporal en el mundo 2D. Se elimina al terminar o al salir del combate.
public class BattleImpactVisual : MonoBehaviour
{
    private SpriteRenderer source, proxy, flashOverlay;
    private BattleSpriteSampler sampler;
    private SpriteRenderer[] ring, sparks;
    private SpriteRenderer[] flash;
    private SpriteRenderer[] bolts;
    private TextMesh number;
    private TextMesh numberShadow;
    private Vector3 origin;
    private Color color, originalColor;
    private float elapsed;
    private bool defeated;
    private bool casting;
    private bool damage;
    private bool electric;
    private bool firstHurtFrame;
    private Vector2 recoilDirection;
    private float reactionDuration;
    private BattleImpactSettings settings;
    private static Sprite pixel;
    private static Material flashMaterial;
    private MaterialPropertyBlock flashProperties;
    private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

    public void Initialize(BaseCharacter target, BattleEffect effect, float amount, bool isDefeated, Vector2 facing, bool reaction, bool isCast = false, bool periodic = false, Vector3? visualPosition = null, BattleImpactSettings impactSettings = null, BattleHitReaction hitReaction = BattleHitReaction.Standard, string label = null)
    {
        settings = impactSettings ?? new BattleImpactSettings();
        defeated = isDefeated;
        casting = isCast;
        damage = effect == BattleEffect.Damage && !casting;
        electric = damage && hitReaction == BattleHitReaction.Electric;
        reactionDuration = electric ? Mathf.Max(.05f, settings.electricAnimationDuration) :
            Mathf.Max(.03f, settings.hurtAnimationDuration);
        var visualProfile = target.characterData != null ? target.characterData.battleVisuals : null;
        firstHurtFrame = damage && !electric && !defeated && visualProfile != null && visualProfile.splitHurtElectricFrames;
        recoilDirection = facing.sqrMagnitude > .001f ? facing.normalized : Vector2.down;
        color = electric ? settings.electricTint : damage ? settings.sparkColor : BattleStatusRules.ColorFor(effect);
        source = target.GetComponentInChildren<SpriteRenderer>();
        int layer = source != null ? source.sortingLayerID : 0;
        int order = source != null ? source.sortingOrder : 0;
        if (!reaction || target.IsDefeatAnimationActive) source = null;
        origin = (visualPosition ?? target.transform.position) + Vector3.up * .4f;
        transform.position = origin;
        if (source != null && reaction)
        {
            BattleSpriteVisibility.Hide(source);
            originalColor = source.color;
            var visual = new GameObject("Reaction", typeof(SpriteRenderer));
            visual.transform.SetParent(source.transform, false);
            proxy = visual.GetComponent<SpriteRenderer>();
            proxy.sortingLayerID = layer;
            proxy.sortingOrder = order;
            proxy.sharedMaterial = source.sharedMaterial;
            if (damage)
            {
                Material selectedMaterial = settings.flashMaterial;
                if (selectedMaterial == null && flashMaterial == null)
                {
                    flashMaterial = Resources.Load<Material>("Shaders/BattleSpriteFlash");
                    if (flashMaterial == null)
                    {
                        var shader = Resources.Load<Shader>("Shaders/BattleSpriteFlash");
                        if (shader != null) flashMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    }
                }
                if (selectedMaterial == null) selectedMaterial = flashMaterial;
                if (selectedMaterial != null)
                {
                    // El sprite base conserva su material iluminado durante todo el efecto.
                    var overlay = new GameObject("Damage flash overlay", typeof(SpriteRenderer));
                    overlay.transform.SetParent(proxy.transform, false);
                    flashOverlay = overlay.GetComponent<SpriteRenderer>();
                    flashOverlay.sharedMaterial = selectedMaterial;
                    flashOverlay.sortingLayerID = layer;
                    flashOverlay.sortingOrder = order + 1;
                    flashProperties = new MaterialPropertyBlock();
                }
            }
            var profile = target.characterData.battleVisuals;
            sampler = new BattleSpriteSampler(profile != null ? profile.ReactionClip(effect, defeated, facing, hitReaction) : null);
        }
        ring = new SpriteRenderer[16];
        sparks = new SpriteRenderer[8];
        for (int i = 0; i < ring.Length; i++) ring[i] = Shape("Ring", layer, order + 10);
        for (int i = 0; i < sparks.Length; i++) sparks[i] = Shape("Spark", layer, order + 11);
        if (damage)
        {
            flash = new SpriteRenderer[2];
            for (int i = 0; i < flash.Length; i++) flash[i] = Shape("Impact flash", layer, order + 12);
        }
        if (electric)
        {
            bolts = new SpriteRenderer[12];
            for (int i = 0; i < bolts.Length; i++) bolts[i] = Shape("Electric arc", layer, order + 13);
        }
        if (casting)
        {
            RenderFrame(0);
            return;
        }
        var text = new GameObject("Amount", typeof(TextMesh));
        text.transform.SetParent(transform, false);
        number = text.GetComponent<TextMesh>();
        number.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        number.GetComponent<MeshRenderer>().sharedMaterial = number.font.material;
        number.GetComponent<MeshRenderer>().sortingLayerID = layer;
        number.GetComponent<MeshRenderer>().sortingOrder = order + (label != null ? 100 : 20);
        number.anchor = TextAnchor.MiddleCenter;
        number.alignment = TextAlignment.Center;
        number.fontSize = 48;
        number.characterSize = .1f;
        number.fontStyle = FontStyle.Bold;
        number.text = label ?? (effect == BattleEffect.Revive ? "¡Resucitado!" : BattleStatusRules.IsStatus(effect) && !periodic ? BattleStatusRules.Name(effect) :
            (effect == BattleEffect.Heal || effect == BattleEffect.Mana || effect == BattleEffect.Regeneration ? "+" : "−") + amount.ToString("0.##"));
        number.color = color;
        if (damage)
        {
            number.characterSize = .13f;
            numberShadow = Instantiate(number.gameObject, transform).GetComponent<TextMesh>();
            numberShadow.name = "Amount shadow";
            numberShadow.GetComponent<MeshRenderer>().sortingOrder = order + 19;
            numberShadow.color = new Color(.18f, .025f, .02f);
        }
        RenderFrame(0);
    }

    private SpriteRenderer Shape(string name, int layer, int order)
    {
        if (pixel == null)
        {
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            pixel.hideFlags = HideFlags.HideAndDontSave;
        }
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(transform, false);
        var r = go.GetComponent<SpriteRenderer>();
        r.enabled = false;
        r.sprite = pixel;
        r.sortingLayerID = layer;
        r.sortingOrder = order;
        return r;
    }

    private void Update()
    {
        if (ring == null) return;
        elapsed += Time.deltaTime;
        float totalDuration = Mathf.Max(Mathf.Max(.05f, settings.duration), damage ? reactionDuration : 0f);
        float t = Mathf.Clamp01(elapsed / totalDuration);
        RenderFrame(t);
        if (t >= 1) Destroy(gameObject);
    }

    private void RenderFrame(float t)
    {
        if (damage && source != null && elapsed >= reactionDuration)
            EndReaction();
        float radius = Mathf.Lerp(.18f, damage ? 1.25f : .95f, Mathf.SmoothStep(0, 1, casting ? 1 - t : t));
        Color fade = color;
        fade.a = 1f - t;
        for (int i = 0; i < ring.Length; i++)
        {
            float angle = i * 360f / ring.Length;
            Vector2 radial = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var r = ring[i];
            r.transform.position = origin + (Vector3)(radial * radius);
            r.transform.rotation = Quaternion.Euler(0, 0, angle + 90);
            r.transform.localScale = new Vector3(radius * .38f, .035f * (1 - t), 1);
            r.color = fade;
            r.enabled = true;
        }
        for (int i = 0; i < sparks.Length; i++)
        {
            float angle = i * 45f + 15f;
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var r = sparks[i];
            r.transform.position = origin + (Vector3)(dir * radius * 1.15f);
            r.transform.rotation = Quaternion.Euler(0, 0, angle);
            r.transform.localScale = new Vector3(.18f * (1 - t), .055f * (1 - t), 1);
            r.color = fade;
            r.enabled = true;
        }
        if (source != null && proxy != null)
        {
            // Los clips Hurt de Link contienen la pose de impacto y después la eléctrica.
            // Un golpe normal conserva la primera pose durante el retroceso.
            float reactionProgress = Mathf.Clamp01(elapsed / reactionDuration);
            float sampleProgress = electric
                ? Mathf.Repeat(reactionProgress * Mathf.Clamp(settings.electricRepetitions, 1, 8), 1f)
                : reactionProgress;
            proxy.sprite = sampler != null ? sampler.Sample(firstHurtFrame ? 0f : sampleProgress, source.sprite) : source.sprite;
            proxy.transform.position = source.transform.position + CharacterLevitation.Offset(source);
            if (damage && !defeated)
            {
                // El retroceso visual es común a todos los personajes, tengan o no clips Hurt.
                float impulse = Mathf.Sin(reactionProgress * Mathf.PI);
                Vector2 offset = -recoilDirection * (settings.hitRecoilDistance * impulse);
                if (electric)
                {
                    Vector2 sideways = new Vector2(-recoilDirection.y, recoilDirection.x);
                    float vibration = Mathf.Sin(reactionProgress * Mathf.PI * 2f *
                        Mathf.Clamp(settings.electricRepetitions, 1, 8));
                    offset += sideways * (settings.electricRecoilDistance * vibration * (1f - reactionProgress));
                }
                proxy.transform.position += (Vector3)offset;
            }
            proxy.flipX = source.flipX;
            if (sampler != null && sampler.TryGetMirror(out bool mirror))
                proxy.flipX = mirror ^ (source.transform.lossyScale.x < 0f);
            proxy.flipY = source.flipY;
            Color tint = Color.Lerp(color, originalColor, Mathf.Clamp01(t * 3));
            if (damage && flashProperties != null)
            {
                float fadeDuration = electric ? reactionDuration : Mathf.Min(reactionDuration, Mathf.Max(.01f, settings.tintDuration));
                float strength = settings.tintIntensity * (1f - Mathf.Clamp01(elapsed / fadeDuration));
                Color hitColor = electric ? settings.electricTint : settings.damageTint;
                if (electric) strength *= .65f + .35f * Mathf.Cos(sampleProgress * Mathf.PI * 2f);
                flashProperties.SetColor(FlashColorId, Color.Lerp(hitColor, Color.white, settings.flashWhiteness));
                flashProperties.SetFloat(FlashAmountId, strength);
                flashOverlay.sprite = proxy.sprite;
                flashOverlay.flipX = proxy.flipX;
                flashOverlay.flipY = proxy.flipY;
                flashOverlay.color = new Color(1f, 1f, 1f, originalColor.a * (defeated ? 1f - t : 1f));
                flashOverlay.SetPropertyBlock(flashProperties);
                tint = originalColor;
            }
            else if (damage)
            {
                Color hitTint = electric ? settings.electricTint : settings.damageTint;
                hitTint.a = originalColor.a;
                float fadeDuration = electric ? reactionDuration : Mathf.Min(reactionDuration, Mathf.Max(.01f, settings.tintDuration));
                float strength = settings.tintIntensity * (1f - Mathf.Clamp01(elapsed / fadeDuration));
                tint = Color.Lerp(originalColor, hitTint, strength);
            }
            if (defeated) tint.a = originalColor.a * (1 - t);
            proxy.color = tint;
        }
        if (bolts != null)
        {
            float alpha = 1f - Mathf.Clamp01(elapsed / reactionDuration);
            for (int i = 0; i < bolts.Length; i++)
            {
                int arc = i / 3, segment = i % 3;
                float side = arc % 2 == 0 ? -1f : 1f;
                float y = -.45f + arc * .32f;
                float jitter = Mathf.Sin(elapsed * 28f + arc * 2f) * .07f;
                Vector2 a = new Vector2(side * (.18f + segment * .13f), y + (segment % 2 == 0 ? 0 : .15f) + jitter);
                Vector2 b = new Vector2(side * (.18f + (segment + 1) * .13f), y + (segment % 2 == 0 ? .15f : 0) + jitter);
                var r = bolts[i];
                r.transform.position = origin + (Vector3)((a + b) * .5f);
                r.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                r.transform.localScale = new Vector3(Vector2.Distance(a, b), .035f * alpha, 1);
                r.color = new Color(.8f, .95f, 1f, alpha);
                r.enabled = true;
            }
        }
        if (flash != null)
        {
            float strength = 1f - Mathf.Clamp01(t / .32f);
            for (int i = 0; i < flash.Length; i++)
            {
                var r = flash[i];
                r.transform.position = origin;
                r.transform.rotation = Quaternion.Euler(0, 0, 45 + i * 90);
                r.transform.localScale = new Vector3(.95f * strength, .11f * strength, 1);
                Color flashTint = settings.flashColor;
                flashTint.a *= strength;
                r.color = flashTint;
                r.enabled = strength > 0f;
            }
        }
        if (number != null)
        {
            number.transform.position = origin + Vector3.up * (1.25f + t * .75f);
            Color c = color;
            c.a = 1 - Mathf.Clamp01((t - .55f) / .45f);
            Color numberTint = damage ? settings.damageNumberColor : c;
            if (damage) numberTint.a *= c.a;
            number.color = numberTint;
            if (numberShadow != null)
            {
                numberShadow.transform.position = number.transform.position + new Vector3(.035f, -.035f, 0);
                numberShadow.color = new Color(.18f, .025f, .02f, c.a);
            }
        }
    }

    private void EndReaction()
    {
        BattleSpriteVisibility.Release(source);
        source = null;
        if (proxy != null)
        {
            proxy.gameObject.SetActive(false);
            Destroy(proxy.gameObject);
        }
        proxy = flashOverlay = null;
        sampler?.Dispose();
        sampler = null;
    }

    private void OnDestroy()
    {
        BattleSpriteVisibility.Release(source);
        sampler?.Dispose();
        if (proxy != null) Destroy(proxy.gameObject);
    }
}
