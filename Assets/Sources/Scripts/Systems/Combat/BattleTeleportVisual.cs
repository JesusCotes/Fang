using UnityEngine;

// Usa la posición de los pies como origen, también cuando el actor está reflejado.
internal sealed class BattleTeleportVisual : System.IDisposable
{
    private const int Size = 64;
    private readonly SpriteRenderer body, effect;
    private readonly Sprite original, pixels;
    private readonly Material normal, dissolve;
    private readonly Texture2D texture;
    private readonly Color32[] buffer = new Color32[Size * Size];
    private readonly BattleVisualProfile profile;
    private readonly float ppu;

    public BattleTeleportVisual(SpriteRenderer proxy, SpriteRenderer source, BattleVisualProfile settings)
    {
        profile = settings;
        body = proxy;
        original = source.sprite;
        normal = source.sharedMaterial;
        ppu = original ? original.pixelsPerUnit : 16f;
        var shader = Resources.Load<Shader>("Shaders/BattleTeleport");
        if (shader && shader.isSupported)
        {
            dissolve = new Material(shader);
            dissolve.SetColor("_Edge", settings.teleportColor);
        }
        texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        pixels = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(.5f, .125f),
            ppu, 0, SpriteMeshType.FullRect);
        effect = new GameObject("Teleport FX", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        effect.transform.SetParent(source.transform, false);
        effect.gameObject.layer = body.gameObject.layer = source.gameObject.layer;
        effect.sortingLayerID = body.sortingLayerID;
        effect.sortingOrder = body.sortingOrder + 1;
        effect.sprite = pixels;
    }

    public void Render(float t)
    {
        if (!body || !effect) return;
        var frames = profile.teleportFrames;
        int index = frames == null || frames.Length == 0 ? -1 :
            Mathf.Min(frames.Length - 1, Mathf.FloorToInt(t * frames.Length / .58f));
        body.sprite = index >= 0 && frames[index] ? frames[index] : original;
        float offset = index >= 0 && profile.teleportOffsets != null && index < profile.teleportOffsets.Length
            ? profile.teleportOffsets[index] : 0;
        body.transform.localPosition = Vector3.right * (body.flipX ? -offset : offset) / ppu;
        float amount = Mathf.InverseLerp(.52f, 1, t);
        body.enabled = t < 1;
        if (profile.dimensionalTeleport)
        {
            body.transform.localScale = new Vector3(Mathf.Max(.02f, 1 - amount * amount), 1, 1);
            body.color = Color.Lerp(Color.white, profile.teleportColor, amount);
        }
        else if (dissolve)
        {
            body.sharedMaterial = amount > 0 ? dissolve : normal;
            dissolve.SetFloat("_Amount", amount);
        }
        else body.color = new Color(1, 1, 1, 1 - amount);

        System.Array.Clear(buffer, 0, buffer.Length);
        float pulse = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.17f, .85f, t));
        Color tint = profile.teleportColor;
        for (int i = 0; i < profile.teleportParticles; i++)
        {
            float x = (Noise(i + 12) - .5f) * (13 + 34 * t);
            float y = Noise(i + 202) * 28 + t * (10 + Noise(i + 100) * 17);
            Color c = i % 3 == 0 ? Color.Lerp(tint, Color.white, .75f) : tint;
            Dot(x, y, c, pulse);
            if (i % 4 == 0) Dot(x, y + 1, c, pulse * .7f);
            if (i % 8 == 0) Dot(x, y - 1, c, pulse * .7f);
        }
        for (int i = 0; i < 52; i++)
        {
            float angle = i * (2 * Mathf.PI / 52);
            Dot(15 * Mathf.Cos(angle), 3 * Mathf.Sin(angle), tint, pulse * .8f);
        }
        if (profile.dimensionalTeleport)
        {
            float strength = profile.teleportFlash * pulse * pulse;
            for (int y = -5; y <= 46; y++)
            {
                float taper = Mathf.Clamp01(1 - Mathf.Abs(y - 18) / 25f);
                for (int x = -10; x <= 10; x++)
                {
                    float intensity = Mathf.Clamp01(1 - Mathf.Abs(x) / (1 + 10 * taper * pulse));
                    Dot(x, y, Color.Lerp(tint, Color.white, Mathf.Pow(intensity, 6)),
                        strength * Mathf.Sqrt(taper) * intensity * intensity);
                }
            }
            for (int x = -18; x <= 18; x++)
                Dot(x, 16, Color.white, strength * pulse * (1 - Mathf.Abs(x) / 19f));
        }
        float flash = profile.teleportFlash * pulse;
        for (int y = -4; y <= 42; y++)
        {
            float alpha = flash * Mathf.Clamp01(1 - Mathf.Abs(y - 18) / 24f);
            Dot(0, y, Color.white, alpha);
            Dot(-1, y, tint, alpha * .6f);
            Dot(1, y, tint, alpha * .6f);
        }
        texture.SetPixels32(buffer);
        texture.Apply(false);
    }

    private static float Noise(int seed) => Mathf.Repeat(Mathf.Sin(seed * 71.39f + 4) * 45783, 1);

    private void Dot(float x, float y, Color color, float alpha)
    {
        int col = Mathf.RoundToInt(x) + 32, row = Mathf.RoundToInt(y) + 8;
        if (col < 0 || col >= Size || row < 0 || row >= Size) return;
        color.a *= alpha;
        if (color.a * 255 > buffer[row * Size + col].a) buffer[row * Size + col] = color;
    }

    public void Dispose()
    {
        if (effect) Object.Destroy(effect.gameObject);
        Object.Destroy(pixels);
        Object.Destroy(texture);
        if (dissolve) Object.Destroy(dissolve);
    }
}
