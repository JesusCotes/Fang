using UnityEngine;

// Efecto temporal en el mundo 2D. Se elimina al terminar o al salir del combate.
public class BattleImpactVisual : MonoBehaviour
{
    private SpriteRenderer source, proxy;
    private bool wasHidden;
    private BattleSpriteSampler sampler;
    private SpriteRenderer[] ring, sparks;
    private TextMesh number;
    private Vector3 origin;
    private Color color, originalColor;
    private float elapsed;
    private bool defeated;
    private bool casting;
    private const float Duration = .58f;
    private static Sprite pixel;

    public void Initialize(BaseCharacter target, BattleEffect effect, float amount, bool isDefeated, Vector2 facing, bool reaction, bool isCast = false)
    {
        defeated = isDefeated;
        casting = isCast;
        color = effect == BattleEffect.Heal ? new Color(.3f, 1f, .55f) :
            effect == BattleEffect.Mana ? new Color(.35f, .7f, 1f) :
            effect == BattleEffect.Poison ? new Color(.75f, .38f, 1f) : new Color(1f, .7f, .3f);
        source = target.GetComponentInChildren<SpriteRenderer>();
        int layer = source != null ? source.sortingLayerID : 0;
        int order = source != null ? source.sortingOrder : 0;
        if (!reaction) source = null;
        origin = target.transform.position + Vector3.up * .4f;
        transform.position = origin;
        if (source != null && reaction)
        {
            wasHidden = source.forceRenderingOff;
            originalColor = source.color;
            var visual = new GameObject("Reaction", typeof(SpriteRenderer));
            visual.transform.SetParent(source.transform, false);
            proxy = visual.GetComponent<SpriteRenderer>();
            proxy.sortingLayerID = layer;
            proxy.sortingOrder = order;
            proxy.sharedMaterial = source.sharedMaterial;
            source.forceRenderingOff = true;
            var profile = target.characterData.battleVisuals;
            sampler = new BattleSpriteSampler(profile != null ? profile.ReactionClip(effect, defeated, facing) : null);
        }
        ring = new SpriteRenderer[16];
        sparks = new SpriteRenderer[8];
        for (int i = 0; i < ring.Length; i++) ring[i] = Shape("Ring", layer, order + 10);
        for (int i = 0; i < sparks.Length; i++) sparks[i] = Shape("Spark", layer, order + 11);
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
        number.GetComponent<MeshRenderer>().sortingOrder = order + 20;
        number.anchor = TextAnchor.MiddleCenter;
        number.alignment = TextAlignment.Center;
        number.fontSize = 48;
        number.characterSize = .1f;
        number.text = effect == BattleEffect.Poison ? "Veneno" :
            (effect == BattleEffect.Heal || effect == BattleEffect.Mana ? "+" : "−") + amount.ToString("0.##");
        number.color = color;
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
        float t = Mathf.Clamp01(elapsed / Duration);
        RenderFrame(t);
        if (t >= 1) Destroy(gameObject);
    }

    private void RenderFrame(float t)
    {
        float radius = Mathf.Lerp(.18f, .95f, Mathf.SmoothStep(0, 1, casting ? 1 - t : t));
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
            proxy.sprite = sampler != null ? sampler.Sample(t, source.sprite) : source.sprite;
            proxy.flipX = source.flipX;
            proxy.flipY = source.flipY;
            Color tint = Color.Lerp(color, originalColor, Mathf.Clamp01(t * 3));
            if (defeated) tint.a = originalColor.a * (1 - t);
            proxy.color = tint;
        }
        if (number != null)
        {
            number.transform.position = origin + Vector3.up * (1.25f + t * .75f);
            Color c = color;
            c.a = 1 - Mathf.Clamp01((t - .55f) / .45f);
            number.color = c;
        }
    }

    private void OnDestroy()
    {
        if (source != null) source.forceRenderingOff = wasHidden;
        sampler?.Dispose();
        if (proxy != null) Destroy(proxy.gameObject);
    }
}
