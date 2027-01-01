using UnityEngine;

// El reloj de estado decide cuándo hay daño. Aquí solo se anima cada aviso recibido.
internal sealed class PoisonVisual : MonoBehaviour
{
    private const int Size = 96;
    private readonly Color32[] pixels = new Color32[Size * Size];
    private BattleAbilityVisualProfile profile;
    private Texture2D texture;
    private Sprite sprite;
    private Material material;
    private Transform victim;
    private float age, pulseStart = -100, fadeStart = -1;
    public int LastPulseFrame { get; private set; } = -1;

    public void Initialize(BattleAbilityVisualProfile settings, BaseCharacter view, bool persistent)
    {
        profile = settings;
        if (persistent) victim = view.transform;
        texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f, 16, 0, SpriteMeshType.FullRect);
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
        if (persistent) DrawCloud();
    }

    private void Dot(float x, float y, Color color, float strength)
    {
        int u = Mathf.RoundToInt(x) + Size/2, v = Mathf.RoundToInt(y) + Size/2;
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

    private void Ring(float x, float y, float radius, Color color, float alpha)
    {
        int steps = Mathf.CeilToInt(radius * 8);
        for (int i = 0; i < steps; i++)
        {
            float angle = i * 2 * Mathf.PI / steps;
            Dot(x + radius * Mathf.Cos(angle), y + radius * Mathf.Sin(angle), color, alpha);
        }
    }

    private void Present()
    {
        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    private Vector3 Position(Vector3 from, Vector3 to, float t) =>
        Vector3.Lerp(from, to, t) + Vector3.up * (4 * profile.arcHeight * t * (1 - t));

    public void Fly(Vector3 from, Vector3 to, float progress)
    {
        System.Array.Clear(pixels, 0, pixels.Length);
        float t = Mathf.InverseLerp(profile.launchAt, 1, progress);
        float charge = Mathf.Clamp01(progress / Mathf.Max(.01f, profile.launchAt));
        transform.position = Position(from, to, t);
        Color green = profile.primaryColor, purple = profile.secondaryColor;
        if (t == 0)
        {
            for (int i = 0; i < profile.particleCount; i++)
            {
                float r = 22 * Mathf.Repeat(i * .618f - charge, 1);
                float a = i * 2.4f + charge * 3;
                Dot(r * Mathf.Cos(a), r * Mathf.Sin(a), i%2==0 ? green : purple, charge);
            }
        }
        for (int i = 1; i <= 16 && t > 0; i++)
        {
            float u = Mathf.Max(0, t - i * .014f);
            Vector3 offset = (Position(from,to,u) - transform.position) * (16 / profile.effectScale);
            Mist(offset.x, offset.y, 9, purple, 1 - i / 17f);
            Dot(offset.x, offset.y + Mathf.Sin(i * 17 + t * 15) * 6, green, 1 - i / 17f);
        }
        Mist(0,0,15,green,charge);
        Mist(0,0,7,green,charge * 2);
        Ring(0,0,charge * 5,Color.Lerp(green,Color.white,.45f),charge);
        Mist(-2,2,3,Color.white,charge);
        Present();
    }

    public void Pulse()
    {
        LastPulseFrame = Time.frameCount;
        pulseStart = age;
        DrawCloud();
    }

    public void Fade() => fadeStart = age;

    private void LateUpdate()
    {
        if (!victim) return;
        transform.position = victim.position + (Vector3)profile.targetOffset;
        age += Time.deltaTime;
        if (fadeStart >= 0 && age - fadeStart >= profile.mistFadeSeconds &&
            age - pulseStart >= profile.poisonPulseSeconds)
        {
            Destroy(gameObject);
            return;
        }
        DrawCloud();
    }

    private void DrawCloud()
    {
        System.Array.Clear(pixels, 0, pixels.Length);
        float fade = fadeStart < 0 ? 1 : Mathf.Clamp01(1 - (age - fadeStart) / profile.mistFadeSeconds);
        float burst = Mathf.Clamp01(1 - age / profile.burstSeconds);
        float pulse = Mathf.Clamp01(1 - (age - pulseStart) / profile.poisonPulseSeconds);
        Color green = profile.primaryColor, purple = profile.secondaryColor;
        for (int i = 0; i < profile.particleCount; i++)
        {
            float phase = Mathf.Repeat(age * .52f + i * .618f, 1);
            float x = Mathf.Sin(13.7f*i) * 16 + Mathf.Sin(age*3+i) * 3;
            float y = phase * 39 - 17;
            float alpha = fade * Mathf.Sin(phase * Mathf.PI);
            Color tint = i%3 == 0 ? purple : green;
            if (i%2 == 0) Mist(x,y,12,tint,alpha * (profile.mistOpacity + burst*.5f + pulse*.25f));
            float radius = 1 + i%3;
            Ring(x,y,radius,tint,alpha*.84f);
            Dot(x-1,y+radius-1,Color.white,alpha);
        }
        if (burst > 0)
        {
            Mist(0,0,25,purple,burst*.8f);
            Ring(0,0,5+19*(1-burst),green,burst);
        }
        if (pulse > 0)
        {
            Mist(0,0,21,green,pulse*.78f);
            Ring(0,0,10+14*(1-pulse),green,pulse);
            Ring(0,0,8+12*(1-pulse),purple,pulse*.85f);
        }
        Present();
    }

    private void OnDestroy()
    {
        if (sprite) Destroy(sprite);
        if (texture) Destroy(texture);
        if (material) Destroy(material);
    }
}
