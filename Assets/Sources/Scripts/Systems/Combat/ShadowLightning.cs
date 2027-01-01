using UnityEngine;

// Un lienzo pixelado por objetivo. El progreso previo al impacto lo dirige WorldBattleMotion.
internal sealed class ShadowLightning : MonoBehaviour
{
    private const int Ppu = 16;
    private BattleAbilityVisualProfile settings;
    private Texture2D texture;
    private Sprite image;
    private Sprite veil;
    private Material unlit;
    private Color32[] pixels;
    private SpriteRenderer shade;
    private Vector2 hand, target, start;
    private int width, height;
    private bool main, vertical, landed;
    private float elapsed;
    private Color violet, white;

    public void Initialize(BattleAbilityVisualProfile profile, Vector3 origin, BaseCharacter victim, bool first)
    {
        settings = profile;
        main = first;
        vertical = profile.delivery == BattleAbilityVisualProfile.Delivery.VerticalBeam;
        violet = profile.primaryColor;
        white = profile.secondaryColor;
        Vector2 end = (Vector2)victim.transform.position + profile.targetOffset;
        Vector2 tip = vertical ? end + Vector2.up * profile.beamHeight : (Vector2)origin;
        Vector2 min = Vector2.Min(Vector2.Min(origin, end), tip) - Vector2.one * 2.5f;
        Vector2 max = Vector2.Max(Vector2.Max(origin, end), tip) + Vector2.one * 2.5f;
        hand = ((Vector2)origin - min) * Ppu;
        target = (end - min) * Ppu;
        start = (tip - min) * Ppu;
        width = Mathf.CeilToInt((max.x - min.x) * Ppu);
        height = Mathf.CeilToInt((max.y - min.y) * Ppu);
        transform.position = new Vector3(min.x, min.y, origin.z);
        pixels = new Color32[width * height];
        texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        image = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.zero, Ppu, 0, SpriteMeshType.FullRect);
        var render = gameObject.AddComponent<SpriteRenderer>();
        var shader = Shader.Find("Sprites/Default");
        if (shader)
        {
            unlit = new Material(shader);
            render.sharedMaterial = unlit;
        }
        render.sprite = image;
        var source = victim.GetComponentInChildren<SpriteRenderer>();
        if (source)
        {
            render.sortingLayerID = source.sortingLayerID;
            render.sortingOrder = source.sortingOrder + 8;
            gameObject.layer = source.gameObject.layer;
        }
        if (main && settings.darkness > 0)
        {
            var go = new GameObject("Shadow veil", typeof(SpriteRenderer));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.transform.position = end;
            go.transform.localScale = Vector3.one * 100;
            shade = go.GetComponent<SpriteRenderer>();
            veil = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
            shade.sprite = veil;
            shade.sortingLayerID = render.sortingLayerID;
            shade.sortingOrder = render.sortingOrder - 2;
        }
    }

    private static Vector2 Polar(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

    private void Dot(Vector2 point, Color c, float alpha)
    {
        int x = Mathf.RoundToInt(point.x), y = Mathf.RoundToInt(point.y);
        if (x < 0 || x >= width || y < 0 || y >= height) return;
        int index = x + y * width;
        c.a *= Mathf.Clamp01(alpha);
        if (pixels[index].a <= c.a * 255) pixels[index] = c;
    }

    private void Glow(Vector2 center, int radius, float alpha)
    {
        for (int x = -radius; x <= radius; x++)
        for (int y = -radius; y <= radius; y++)
        {
            float f = 1 - (x*x + y*y) / (float)(radius*radius);
            if (f > 0) Dot(center + new Vector2(x, y), violet, f*f*alpha);
        }
    }

    private void Ring(Vector2 center, float radius, float alpha)
    {
        for (int i = 0; i < 144; i++)
        {
            Vector2 p = Polar(i * Mathf.PI / 72);
            p.y *= .27f;
            Dot(center + p * radius, i % 12 < 3 ? white : violet, alpha);
        }
    }

    private void Bolt(Vector2 a, Vector2 b, int seed, float intensity, bool branch = false)
    {
        Vector2 normal = Vector2.Perpendicular((b - a).normalized);
        int count = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(a, b) / 6));
        Vector2 prev = a;
        int thickness = branch ? 0 : Mathf.Clamp(Mathf.RoundToInt(settings.beamWidth * Ppu * .5f), 1, 5);
        for (int i = 1; i <= count; i++)
        {
            Vector2 next = Vector2.Lerp(a, b, i / (float)count);
            if (i < count) next += normal * Mathf.Sin(seed * 23 + i * 17.7f) * (branch ? 2 : 5);
            if (!branch) Glow(next, 14, intensity * .85f);
            int steps = Mathf.CeilToInt(Vector2.Distance(prev, next));
            for (int j = 0; j <= steps; j++)
            {
                Vector2 p = Vector2.Lerp(prev, next, j / (float)Mathf.Max(steps, 1));
                for (int k = -thickness; k <= thickness; k++)
                    Dot(p + normal * k, k == 0 ? white : violet, intensity);
            }
            prev = next;
        }
    }

    public void Draw(float progress)
    {
        System.Array.Clear(pixels, 0, pixels.Length);
        float fade = 1 - Mathf.Clamp01(elapsed / settings.burstSeconds);
        float charge = Mathf.SmoothStep(0, 1, progress * 1.5f) * fade;
        float travel = Mathf.InverseLerp(settings.launchAt, 1, progress);
        float beam = 1 - Mathf.Clamp01(elapsed / settings.dischargeSeconds);
        int seed = Mathf.FloorToInt((progress + elapsed) * 14);
        if (shade) shade.color = new Color(.035f, .01f, .12f, charge * settings.darkness);
        if (main && !settings.castPrefab && beam > 0)
        {
            Glow(hand, 18, charge * beam);
            for (int i = 0; i < settings.particleCount; i++)
            {
                float r = Mathf.Repeat(i * .618f - progress, 1);
                Dot(hand + Polar(i * 2.4f + progress * 3) * r * 26, i % 2 == 0 ? white : violet, charge * beam);
            }
            Bolt(hand - new Vector2(4, 3), hand + new Vector2(4, 3), seed, charge * beam, true);
        }
        Vector2 feet = target - settings.targetOffset * Ppu;
        if (vertical)
        {
            float size = 21 * settings.effectScale * charge;
            Glow(start, 21, charge * .7f);
            Ring(start, size, charge);
            Ring(start, size * .7f, charge);
            Ring(feet, size * .8f, charge);
        }
        if (travel > 0 && beam > 0)
        {
            Vector2 head = Vector2.Lerp(start, target, travel);
            Bolt(start, head, seed, beam);
            Vector2 dir = (head - start).normalized;
            for (int i = 0; i < settings.branches; i++)
            {
                var fork = Vector2.Lerp(start, head, (i + 1f) / (settings.branches + 1));
                Bolt(fork, fork + (dir + Vector2.Perpendicular(dir) * (i%2 == 0 ? -1 : 1)) * 15 * travel, seed+i, beam*.86f, true);
            }
        }
        if (landed)
        {
            Glow(target, 27, fade * fade);
            Ring(feet, (1 - fade) * 32 * settings.effectScale, fade);
            for (int i = 0; i < settings.particleCount; i++)
            {
                Vector2 ray = Polar(i * 2.4f);
                Vector2 p = target + ray * (7 + (1 - fade) * (14 + i%13));
                Dot(p, white, fade);
                if (i % 4 == 0) Bolt(p, p + Vector2.Perpendicular(ray) * 7, seed+i, fade, true);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    public void Discharge()
    {
        landed = true;
        Draw(1);
    }

    private void Update()
    {
        if (!landed) return;
        elapsed += Time.deltaTime;
        if (elapsed >= settings.burstSeconds) Destroy(gameObject);
        else Draw(1);
    }

    private void OnDestroy()
    {
        if (unlit) Destroy(unlit);
        if (veil) Destroy(veil);
        if (image) Destroy(image);
        if (texture) Destroy(texture);
    }
}
