using UnityEngine;

internal sealed class SlowClockVisual : MonoBehaviour
{
    private const int Size = 96;
    private readonly Color32[] pixels = new Color32[Size * Size];
    private BattleAbilityVisualProfile profile;
    private Texture2D texture;
    private Sprite sprite;
    private Material material;
    private Transform victim;
    private float age, fadeStart = -1;

    public void Initialize(BattleAbilityVisualProfile settings, BaseCharacter view)
    {
        profile = settings;
        victim = view.transform;
        texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(.5f, .25f), 16, 0, SpriteMeshType.FullRect);
        var renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        var shader = Shader.Find("Sprites/Default");
        if (shader) renderer.sharedMaterial = material = new Material(shader);
        if (view.TryGetComponent<SpriteRenderer>(out var source))
        {
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder + 7;
            gameObject.layer = source.gameObject.layer;
        }
        Draw();
    }

    private void Dot(float x, float y, Color color, float strength)
    {
        int u = Mathf.RoundToInt(x) + Size/2, v = Mathf.RoundToInt(y) + Size/4;
        if (u < 0 || v < 0 || u >= Size || v >= Size) return;
        int index = v * Size + u;
        color.a *= Mathf.Clamp01(strength);
        if (pixels[index].a <= color.a * 255) pixels[index] = color;
    }

    private void Mist(float x, float y, int radius, Color color, float opacity)
    {
        for (int i = -radius; i <= radius; i++)
        for (int j = -radius; j <= radius; j++)
        {
            float f = 1 - (i*i + j*j) / (float)(radius*radius);
            if (f > 0) Dot(x+i, y+j, color, f*f*opacity);
        }
    }

    private static Vector2 Radial(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

    private void Line(Vector2 a, Vector2 b, Color color, float alpha)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) * 1.4f));
        for (int i = 0; i <= steps; i++)
        {
            var p = Vector2.Lerp(a, b, i / (float)steps);
            Dot(p.x, p.y, color, alpha);
        }
    }

    private void Draw()
    {
        System.Array.Clear(pixels, 0, pixels.Length);
        Color blue = profile.primaryColor, white = profile.secondaryColor;
        float fade = fadeStart < 0 ? 1 : Mathf.Clamp01(1 - (age - fadeStart) / profile.temporalFadeSeconds);
        float phase = age / profile.clockSeconds;
        float face = fade * Mathf.Clamp01((1 - phase) * 4);
        float aura = fade * Mathf.Lerp(profile.temporalAuraOpacity, 1, Mathf.Clamp01(1 - phase));
        Vector2 center = new Vector2(0, 22);
        float radius = 21 * Mathf.SmoothStep(.4f, 1, phase * 6);
        Mist(0, 0, 18, blue, .45f * aura);
        if (face > 0) Mist(0, 22, 30, blue, .32f * face);
        for (int i = 0; i < 180; i++)
        {
            Vector2 d = Radial(i * Mathf.PI / 90);
            Dot(d.x * 21, d.y * 5, blue, aura);
            if (i % 15 < 9) Dot(d.x * 18, d.y * 4, white, aura * .75f);
            if (face <= 0) continue;
            Dot(d.x * radius, 22 + d.y * radius, white, face);
            Dot(d.x * (radius + 2), 22 + d.y * (radius + 2), blue, face);
            if (i % 15 == 0)
                Line(center + d * (radius - (i%45 == 0 ? 5 : 3)), center + d * radius, white, face);
        }
        if (face > 0)
        {
            float angle = age * 2 * Mathf.PI * profile.reverseTurnsPerSecond;
            Line(center, center + Radial(Mathf.PI/2 + angle) * radius * .8f, white, face);
            Line(center, center + Radial(2.7f + angle / 4) * radius * .52f, blue, face);
            Mist(0,22,3,white,face);
        }
        float split = Mathf.Clamp01((phase - .73f) * 3);
        for (int i = 0; i < profile.particleCount; i++)
        {
            if (split > 0 && split < 1)
            {
                var d = Radial(i * 2.4f);
                var p = center + d * (radius + split * 13);
                Line(p, p + Vector2.Perpendicular(d) * 4, i%2 == 0 ? white : blue, fade * (1 - split));
            }
            var orbit = Radial(i * 2.4f + age * .83f);
            float x = orbit.x * (15 + i%5);
            float y = Mathf.Repeat(age * 6 + i * 13.3f, 34);
            float alpha = Mathf.Sin(y * Mathf.PI / 34) * aura;
            Dot(x, y, white, alpha);
            Dot(x, y + 1, blue, alpha);
            Dot(x, y - 1, blue, alpha);
            Dot(x - 1, y, blue, alpha);
            Dot(x + 1, y, blue, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    public void Fade() => fadeStart = age;

    private void LateUpdate()
    {
        age += Time.deltaTime;
        if (!victim || (fadeStart >= 0 && age - fadeStart >= profile.temporalFadeSeconds))
        {
            Destroy(gameObject);
            return;
        }
        transform.position = victim.position + (Vector3)profile.targetOffset;
        Draw();
    }

    private void OnDestroy()
    {
        if (sprite) Destroy(sprite);
        if (texture) Destroy(texture);
        if (material) Destroy(material);
    }
}
