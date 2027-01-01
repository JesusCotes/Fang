using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class FangPartyRow : MonoBehaviour
{
    [System.NonSerialized] public BattleParticipant Actor;
    [System.NonSerialized] public BaseCharacter Character;
    public RectTransform Root, Hp, Mp, Atb;
    public TextMeshProUGUI Name, Tag, HpText, MpText, AtbText;
    public Button Button;
    public Image Marker, Status, Icon;
    [System.NonSerialized] public int LastHp = -1, LastMp = -1, LastPercent = -1;
    [Min(0)] public float stagger = .055f, resourceSeconds = .25f;
    [Range(0, .3f)] public float markerPulse = .14f;
    private CanvasGroup fade;
    private float delay, start, changed;
    private Vector2 from, target;
    private Vector3 markerScale;
    private bool initialized, entered;
    private Image atbImage;
    private Color normalAtb;

    public void SetSlowed(bool slowed)
    {
        if (atbImage) atbImage.color = slowed ? new Color32(98, 158, 255, 255) : normalAtb;
    }

    public void Prepare(int index)
    {
        if (!atbImage && Atb && Atb.TryGetComponent(out atbImage)) normalAtb = atbImage.color;
        delay = Mathf.Min(index * stagger, .2f);
        markerScale = Marker.transform.localScale;
        if (!TryGetComponent(out fade)) fade = gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0;
    }

    private void OnEnable() => start = Time.unscaledTime;

    public void ResourcesChanged(Vector2 values)
    {
        if (initialized && values == target) return;
        from = new Vector2(Hp.anchorMax.x, Mp.anchorMax.x);
        target = values;
        changed = Time.unscaledTime;
        if (!initialized || resourceSeconds <= 0) SetBars(target);
        else return;
        initialized = true;
        from = target;
    }

    private void SetBars(Vector2 values)
    {
        Hp.anchorMax = new Vector2(values.x, 1);
        Mp.anchorMax = new Vector2(values.y, 1);
    }

    private void Update()
    {
        if (fade == null) return;
        float now = Time.unscaledTime;
        if (!entered)
        {
            fade.alpha = Mathf.Clamp01((now - start - delay) / .14f);
            entered = fade.alpha >= 1;
        }
        if (Marker.enabled)
            Marker.transform.localScale = markerScale * (1 + markerPulse * Mathf.Sin(now * 5));
        if (from == target) return;
        float t = resourceSeconds > 0 ? Mathf.Clamp01((now - changed) / resourceSeconds) : 1;
        SetBars(Vector2.Lerp(from, target, t * (2 - t)));
        if (t >= 1) from = target;
    }
}
