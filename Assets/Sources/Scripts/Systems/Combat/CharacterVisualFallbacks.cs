using UnityEngine;

[System.Serializable]
public sealed class CharacterVisualFallbacks
{
    public bool enabled = true;
    [Header("Ataque sin clip")]
    [Min(0)] public float lungeDistance = .34f;
    [Range(0, .3f)] public float squash = .12f;
    [Header("Lanzamiento sin clip")]
    [Min(0)] public float castLift = .17f;
    public Color castTint = new Color(.45f, .9f, 1f, .52f);
    [Header("Posturas sin animación")]
    public bool showGuard = true, showBreak = true, showStun = true;
    public Color guardColor = new Color(.32f, .94f, 1);
    public Color breakColor = new Color(1, .42f, .18f);
    public Color stunColor = new Color(1, .88f, .22f);
    public Vector2 iconOffset = new Vector2(.48f, .05f);
    [Min(.1f)] public float iconScale = 1f;
    [Header("Derrota de enemigos sin animación")]
    public bool fadeOnDefeat = true;
    [Min(0)] public float fadeSeconds = .6f;

    // El impacto ocurre al 60 % de la acción. Sólo se mueve la copia visual.
    internal void DrawAction(SpriteRenderer body, Vector2 facing, bool casting, float t, SpriteRenderer glow)
    {
        float peak = Mathf.SmoothStep(0, 1, t < .6f ? t / .6f : (1 - t) / .4f);
        if (casting)
        {
            body.transform.position += Vector3.up * (castLift * peak);
            if (glow)
            {
                glow.sprite = body.sprite;
                glow.flipX = body.flipX;
                glow.flipY = body.flipY;
                glow.color = new Color(1, 1, 1, body.color.a * peak);
            }
            return;
        }
        float thrust = t < .35f ? -.25f * Mathf.SmoothStep(0, 1, t / .35f) :
            t < .6f ? Mathf.SmoothStep(-.25f, 1, (t - .35f) / .25f) : peak;
        body.transform.position += (Vector3)facing * (lungeDistance * thrust);
        float stretch = squash * thrust;
        body.transform.localScale = new Vector3(1 + stretch, 1 - stretch, 1);
    }
}

// Iconos de píxel sin colliders, independientes del HUD y de la escala horizontal del actor.
internal sealed class BattlePoseIcon
{
    private static readonly string[][] patterns =
    {
        new[] { "...###...", ".##+++##.", "#+++##++#", "#+++##++#", "#+++##++#", ".#++##+#.", ".##+#+##.", "..#####..", "....#...." },
        new[] { "#..##..#.", ".#.##.#..", "...##...#", "##..#..#.", "...##....", "..#..#.##", ".#..#....", "#..#..#..", "...#...#." },
        new[] { "....#....", "...###...", "...###...", "#########", ".###+###.", "..#####..", "..#####..", ".###.###.", ".#.....#." }
    };
    private static readonly Sprite[] symbols = new Sprite[3];
    private static Material unlit;
    private SpriteRenderer icon;
    private SpriteRenderer source;

    private static Sprite Symbol(int index)
    {
        if (symbols[index]) return symbols[index];
        var tex = new Texture2D(11, 11, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[121];
        for (int pass = 0; pass < 2; pass++)
        for (int y = 0; y < 9; y++)
        for (int x = 0; x < 9; x++)
        {
            char c = patterns[index][y][x];
            if (c == '.') continue;
            int i = (9 - y) * 11 + x + 1;
            if (pass == 0)
                pixels[i-1] = pixels[i+1] = pixels[i-11] = pixels[i+11] = new Color32(28, 24, 55, 255);
            else pixels[i] = c == '+' ? new Color32(140, 175, 210, 255) : new Color32(255, 255, 255, 255);
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return symbols[index] = Sprite.Create(tex, new Rect(0, 0, 11, 11), Vector2.one * .5f, 16, 0, SpriteMeshType.FullRect);
    }

    public void Hide() { if (icon) icon.enabled = false; }

    public void Draw(BaseCharacter owner, BattleParticipant actor, CharacterVisualFallbacks settings)
    {
        int index = actor.IsStunned ? 2 : actor.IsBroken ? 1 : 0;
        if (!(index == 2 ? settings.showStun : index == 1 ? settings.showBreak : settings.showGuard))
        { Hide(); return; }
        if (!source) source = owner.GetComponentInChildren<SpriteRenderer>();
        if (!source || !source.sprite) { Hide(); return; }
        if (!icon)
        {
            icon = new GameObject("Battle pose icon", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            icon.transform.SetParent(owner.transform, false);
            icon.gameObject.layer = source.gameObject.layer;
            if (!unlit && Shader.Find("Sprites/Default") is Shader shader)
                unlit = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (unlit) icon.sharedMaterial = unlit;
        }
        icon.enabled = true;
        icon.sprite = Symbol(index);
        icon.sortingLayerID = source.sortingLayerID;
        icon.sortingOrder = source.sortingOrder + 10;
        icon.color = index == 2 ? settings.stunColor : index == 1 ? settings.breakColor : settings.guardColor;
        var bounds = source.bounds;
        float phase = Time.time * 6;
        icon.transform.position = new Vector3(bounds.center.x, bounds.max.y + .06f * Mathf.Sin(phase), bounds.center.z)
            + (Vector3)settings.iconOffset;
        icon.transform.localScale = Vector3.one * settings.iconScale;
        icon.transform.localRotation = Quaternion.Euler(0, 0, index == 2 ? 20 * Mathf.Sin(phase) : 0);
    }
}
