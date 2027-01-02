using UnityEngine;

/// <summary>Eleva únicamente la representación visual. Las distancias se expresan en píxeles del sprite.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(BaseCharacter), typeof(SpriteRenderer))]
[DefaultExecutionOrder(900)]
public sealed class CharacterLevitation : MonoBehaviour
{
    [SerializeField] private bool inExploration;
    [SerializeField] private bool inBattle = true;
    [SerializeField, Min(0)] private float heightPixels = 6;
    [SerializeField, Min(0)] private float oscillationPixels = 1.25f;
    [SerializeField, Min(.05f)] private float periodSeconds = 1.6f;
    [SerializeField, Min(0)] private float riseSeconds = .8f;
    [SerializeField, Min(0)] private float landSeconds = .65f;
    [SerializeField] private bool groundShadow = true;
    [SerializeField] private Vector2 shadowOffsetPixels;
    [SerializeField] private Color shadowTint = new Color(.08f, .035f, .14f, .42f);

    private BaseCharacter actor;
    private BattleForm form;
    private SpriteRenderer source, body, shadow;
    private Sprite ellipse;
    private Texture2D texture;
    private float progress, phase;
    private bool hiding;
    internal bool HidingSource => hiding;
    public float Height { get; private set; }

    internal static Vector3 Offset(SpriteRenderer renderer) =>
        renderer.TryGetComponent<CharacterLevitation>(out var lift) ? Vector3.up * lift.Height : Vector3.zero;

    private void Awake()
    {
        actor = GetComponent<BaseCharacter>();
        form = GetComponent<BattleForm>();
        source = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        bool flying = actor.currentHealth > 0 && !actor.IsDefeatAnimationActive &&
            (actor.characterState == CharacterState.Battle ? inBattle : inExploration);
        float duration = flying ? riseSeconds : landSeconds;
        progress = Mathf.MoveTowards(progress, flying ? 1 : 0, duration <= 0 ? 1 : Time.deltaTime / duration);
        if (progress <= 0 || !source.sprite)
        {
            Release();
            return;
        }

        if (!body) body = CreateRenderer("Levitación");
        if (!hiding)
        {
            BattleSpriteVisibility.Hide(source);
            hiding = true;
        }

        bool transformed = form && form.Active;
        float height = transformed ? form.heightPixels : heightPixels;
        float amplitude = transformed ? form.oscillationPixels : oscillationPixels;
        float period = transformed ? form.periodSeconds : periodSeconds;
        phase = (phase + Time.deltaTime / Mathf.Max(.05f, period)) % 1f;
        float blend = Mathf.SmoothStep(0, 1, progress);
        float unit = Mathf.Abs(transform.lossyScale.y) / source.sprite.pixelsPerUnit;
        Height = unit * blend * (height + Mathf.Min(height, amplitude) * Mathf.Sin(phase * 2 * Mathf.PI));
        body.transform.position = transform.position + Vector3.up * Height;
        body.sprite = source.sprite;
        body.flipX = source.flipX;
        body.flipY = source.flipY;
        body.color = source.color;
        body.sharedMaterial = source.sharedMaterial;
        body.maskInteraction = source.maskInteraction;
        body.sortingLayerID = source.sortingLayerID;
        body.sortingOrder = source.sortingOrder;
        body.enabled = source.enabled && BattleSpriteVisibility.OnlyLevitation(source);

        if (groundShadow && !shadow) CreateShadow();
        if (!shadow) return;
        shadow.enabled = groundShadow && body.enabled;
        shadow.transform.localPosition = (Vector3)shadowOffsetPixels / source.sprite.pixelsPerUnit;
        shadow.transform.localScale = Vector3.one * (16f / source.sprite.pixelsPerUnit) * (transformed ? form.shadowScale : 1f);
        shadow.sortingLayerID = source.sortingLayerID;
        shadow.sortingOrder = source.sortingOrder - 1;
        Color tint = shadowTint;
        tint.a *= blend * source.color.a;
        shadow.color = tint;
    }

    private SpriteRenderer CreateRenderer(string label)
    {
        var child = new GameObject(label) { layer = gameObject.layer };
        child.transform.SetParent(transform, false);
        return child.AddComponent<SpriteRenderer>();
    }

    private void CreateShadow()
    {
        shadow = CreateRenderer("Sombra");
        texture = new Texture2D(14, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 14; x++)
                texture.SetPixel(x, y, (y == 0 || y == 3) && (x < 3 || x > 10) ? Color.clear : Color.white);
        texture.Apply(false, true);
        ellipse = Sprite.Create(texture, new Rect(0, 0, 14, 4), Vector2.one * .5f, 16);
        shadow.sprite = ellipse;
    }

    private void Release()
    {
        if (hiding) BattleSpriteVisibility.Release(source);
        hiding = false;
        if (body) body.enabled = false;
        if (shadow) shadow.enabled = false;
        Height = phase = 0;
    }

    private void OnDisable()
    {
        progress = 0;
        Release();
    }

    private void OnDestroy()
    {
        if (body) Destroy(body.gameObject);
        if (shadow) Destroy(shadow.gameObject);
        if (ellipse) Destroy(ellipse);
        if (texture) Destroy(texture);
    }
}

