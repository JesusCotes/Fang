using UnityEngine;

[System.Serializable]
public class BattleParryVisualSettings
{
    [Min(.15f)] public float duration = .75f;
    [Min(.1f)] public float shieldScale = .85f;
    public Color shieldColor = new Color(.48f, .86f, 1f);
    public Color impactColor = new Color(1f, .88f, .52f);
    [Header("Texto del parry")]
    public string text = "PARRY!";
    [Tooltip("Fuente de Unity para el texto. Si queda vacía se usa LegacyRuntime.")]
    public Font textFont;
    [Tooltip("Tamaño del texto en relación con la altura del personaje.")]
    [Min(.01f)] public float textSize = .065f;
    [Tooltip("Resolución de los glifos de una fuente dinámica. El tamaño visible se ajusta con Text Size.")]
    [Range(12, 128)] public int textResolution = 48;
    public FontStyle textStyle = FontStyle.Bold;
    [Tooltip("Altura inicial sobre el centro del personaje, relativa a su altura.")]
    public float textHeight = .78f;
    public Color textColor = new Color(.9f, .98f, 1f);
    public Color textOutlineColor = new Color(.035f, .13f, .23f);
}

// Impacto breve en el mundo 2D. Vive bajo WorldBattleMotion y se destruye al terminar.
public sealed class BattleParryVisual : MonoBehaviour
{
    private const int SparkCount = 10;
    private const int RingCount = 12;
    private static Sprite shieldSprite, pixelSprite;
    private static Font defaultFont;
    private Font textFont;
    private string titleText;
    private int textResolution;
    private BaseCharacter defender;
    private BattleParryVisualSettings settings;
    private Vector2 direction, centerOffset;
    private float height, elapsed;
    private SpriteRenderer shield;
    private SpriteRenderer[] sparks, ring, flash;
    private TextMesh title;
    private TextMesh[] shadows;

    public void Initialize(BaseCharacter target, BaseCharacter attacker, BattleParryVisualSettings visualSettings)
    {
        defender = target;
        settings = visualSettings ?? new BattleParryVisualSettings();
        var source = target.GetComponentInChildren<SpriteRenderer>();
        height = source != null ? Mathf.Max(.6f, source.bounds.size.y) : 1.5f;
        Vector3 center = source != null ? source.bounds.center : target.transform.position + Vector3.up * height * .5f;
        centerOffset = (Vector2)(center - target.transform.position);
        direction = attacker != null ? (Vector2)(attacker.transform.position - target.transform.position) : Vector2.right;
        direction = direction.sqrMagnitude > .001f ? direction.normalized : Vector2.right;
        int layer = source != null ? source.sortingLayerID : 0;
        int order = source != null ? source.sortingOrder : 0;
        EnsureSprites();
        shield = MakeSprite("Escudo", shieldSprite, layer, order + 14);
        sparks = new SpriteRenderer[SparkCount];
        ring = new SpriteRenderer[RingCount];
        flash = new SpriteRenderer[2];
        for (int i = 0; i < sparks.Length; i++) sparks[i] = MakeSprite("Chispa", pixelSprite, layer, order + 16);
        for (int i = 0; i < ring.Length; i++) ring[i] = MakeSprite("Onda", pixelSprite, layer, order + 15);
        for (int i = 0; i < flash.Length; i++) flash[i] = MakeSprite("Destello", pixelSprite, layer, order + 17);
        if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textFont = settings.textFont != null ? settings.textFont : defaultFont;
        titleText = string.IsNullOrEmpty(settings.text) ? "PARRY!" : settings.text;
        textResolution = Mathf.Clamp(settings.textResolution, 12, 128);
        if (textFont.dynamic) textFont.RequestCharactersInTexture(titleText, textResolution, settings.textStyle);
        shadows = new TextMesh[4];
        for (int i = 0; i < shadows.Length; i++)
            shadows[i] = MakeText("Borde parry", layer, order + 25, settings.textOutlineColor);
        title = MakeText("PARRY", layer, order + 26, settings.textColor);
        Render(0);
    }

    private SpriteRenderer MakeSprite(string name, Sprite sprite, int layer, int order)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(transform, false);
        var renderer = go.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = layer;
        renderer.sortingOrder = order;
        return renderer;
    }

    private TextMesh MakeText(string name, int layer, int order, Color color)
    {
        var go = new GameObject(name, typeof(TextMesh));
        go.transform.SetParent(transform, false);
        var mesh = go.GetComponent<TextMesh>();
        mesh.font = textFont;
        mesh.fontSize = textResolution;
        mesh.characterSize = height * Mathf.Max(.01f, settings.textSize);
        mesh.fontStyle = settings.textStyle;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.text = titleText;
        mesh.color = color;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = textFont.material;
        renderer.sortingLayerID = layer;
        renderer.sortingOrder = order;
        return mesh;
    }

    private void Update()
    {
        if (defender == null || shield == null) { Destroy(gameObject); return; }
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(.15f, settings.duration));
        Render(t);
        if (t >= 1) Destroy(gameObject);
    }

    private void Render(float t)
    {
        Vector2 center = (Vector2)defender.transform.position + centerOffset;
        Vector2 hit = center + direction * (height * .32f);
        Vector3 hitWorld = new Vector3(hit.x, hit.y, defender.transform.position.z);
        float pop = Mathf.Sin(Mathf.Clamp01(t / .19f) * Mathf.PI * .5f);
        float fade = 1f - Mathf.Clamp01((t - .22f) / .78f);
        float size = height * Mathf.Max(.1f, settings.shieldScale) * Mathf.Lerp(.55f, 1f, pop);
        shield.transform.position = hitWorld;
        shield.transform.rotation = Quaternion.Euler(0, 0, -direction.x * (12f - 8f * t));
        shield.transform.localScale = Vector3.one * size;
        Color shieldTint = settings.shieldColor;
        shieldTint.a *= fade;
        shield.color = shieldTint;
        float radius = height * Mathf.Lerp(.16f, .78f, 1f - (1f - t) * (1f - t));
        Color impact = settings.impactColor;
        impact.a *= fade;
        for (int i = 0; i < ring.Length; i++)
        {
            float angle = i * 360f / ring.Length;
            Vector2 radial = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var piece = ring[i];
            piece.transform.position = hitWorld + (Vector3)(radial * radius);
            piece.transform.rotation = Quaternion.Euler(0, 0, angle + 90);
            piece.transform.localScale = new Vector3(radius * .36f, height * .018f * fade, 1);
            piece.color = impact;
        }
        for (int i = 0; i < sparks.Length; i++)
        {
            float angle = i * 36f + 11f;
            Vector2 radial = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var spark = sparks[i];
            spark.transform.position = hitWorld + (Vector3)(radial * radius * (1.12f + (i % 3) * .12f));
            spark.transform.rotation = Quaternion.Euler(0, 0, angle);
            spark.transform.localScale = new Vector3(height * .15f * fade, height * .035f * fade, 1);
            spark.color = impact;
        }
        float flashStrength = 1f - Mathf.Clamp01(t / .38f);
        for (int i = 0; i < flash.Length; i++)
        {
            var ray = flash[i];
            ray.transform.position = hitWorld;
            ray.transform.rotation = Quaternion.Euler(0, 0, 45 + i * 90);
            ray.transform.localScale = new Vector3(height * .5f * flashStrength, height * .045f * flashStrength, 1);
            ray.color = new Color(1f, .97f, .8f, flashStrength);
        }
        Vector3 textPosition = new Vector3(center.x, center.y + height * (settings.textHeight + t * .38f), defender.transform.position.z);
        float textPop = 1f + .2f * (1f - pop);
        Quaternion textRotation = Quaternion.Euler(0, 0, -5);
        title.transform.position = textPosition;
        title.transform.rotation = textRotation;
        title.transform.localScale = Vector3.one * textPop;
        Color titleColor = settings.textColor;
        titleColor.a *= fade;
        title.color = titleColor;
        for (int i = 0; i < shadows.Length; i++)
        {
            Vector2 offset = new Vector2(i == 0 || i == 2 ? -1 : 1, i < 2 ? -1 : 1) * (height * .014f);
            shadows[i].transform.position = textPosition + (Vector3)offset;
            shadows[i].transform.rotation = textRotation;
            shadows[i].transform.localScale = Vector3.one * textPop;
            Color outline = settings.textOutlineColor;
            outline.a *= fade;
            shadows[i].color = outline;
        }
    }

    private static void EnsureSprites()
    {
        if (pixelSprite == null)
        {
            pixelSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1);
            pixelSprite.hideFlags = HideFlags.HideAndDontSave;
        }
        if (shieldSprite != null) return;
        const int width = 128, height = 160;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Escudo de parry";
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Vector2[] outline =
        {
            new Vector2(-.78f, .64f), new Vector2(0, .9f), new Vector2(.78f, .64f),
            new Vector2(.7f, -.18f), new Vector2(.45f, -.57f), new Vector2(0, -.91f),
            new Vector2(-.45f, -.57f), new Vector2(-.7f, -.18f)
        };
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Vector2 p = new Vector2((x + .5f) / width * 2 - 1, (y + .5f) / height * 2 - 1);
            bool inside = false;
            float edge = float.PositiveInfinity;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[j], b = outline[i];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
                edge = Mathf.Min(edge, SegmentDistance(p, a, b));
            }
            if (!inside) continue;
            float border = SoftLine(edge, .045f, .085f);
            float inner = SoftLine(Mathf.Abs(edge - .14f), .012f, .028f);
            float chevron = SoftLine(Mathf.Abs(p.y - (.24f - Mathf.Abs(p.x) * .65f)), .025f, .055f);
            float diamond = SoftLine(Mathf.Abs(Mathf.Abs(p.x) + Mathf.Abs(p.y + .24f) * .8f - .2f), .025f, .05f);
            float detail = Mathf.Max(Mathf.Max(border, inner * .75f), Mathf.Max(chevron, diamond));
            float sheen = Mathf.Clamp01(.5f + (p.y - p.x) * .3f);
            float alpha = Mathf.Lerp(.4f + sheen * .16f, .98f, detail);
            float brightness = Mathf.Lerp(.68f + sheen * .25f, 1f, detail);
            pixels[y * width + x] = new Color(brightness, brightness, brightness, alpha);
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        shieldSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), height);
        shieldSprite.hideFlags = HideFlags.HideAndDontSave;
    }

    private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        return Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude));
    }

    private static float SoftLine(float value, float inner, float outer) =>
        1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(inner, outer, value));
}
