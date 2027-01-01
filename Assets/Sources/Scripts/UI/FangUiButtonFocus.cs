using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Un borde fino mantiene visible el foco con ratón, tacto y navegación.
public sealed class FangUiButtonFocus : MonoBehaviour, ISelectHandler, IDeselectHandler,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
{
    [Min(0)] public float focusSeconds = .1f, pressSeconds = .08f;
    [Range(.9f, 1)] public float pressedScale = .96f;
    private Coroutine pulse;
    private Vector3 initialScale;
    private bool held;
    public void OnPointerDown(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) Press(true);
    }
    public void OnPointerUp(PointerEventData e) => held = false;
    public void OnSubmit(BaseEventData e) => Press(false);
    private void Press(bool hold)
    {
        if (!isActiveAndEnabled || pressSeconds <= 0 || !GetComponent<Button>().IsInteractable()) return;
        held = hold;
        if (pulse == null) { initialScale = transform.localScale; pulse = StartCoroutine(Pulse()); }
    }
    private System.Collections.IEnumerator Pulse()
    {
        float t = 0;
        do
        {
            t = Mathf.Min(1, t + Time.unscaledDeltaTime / Mathf.Max(.001f, pressSeconds));
            transform.localScale = initialScale * Mathf.Lerp(1, pressedScale, t);
            yield return null;
        } while (t < 1 || held);
        while (t > 0)
        {
            t = Mathf.Max(0, t - Time.unscaledDeltaTime / Mathf.Max(.001f, pressSeconds));
            transform.localScale = initialScale * Mathf.Lerp(1, pressedScale, t);
            yield return null;
        }
        pulse = null;
    }
    [SerializeField] private RectTransform frame;
    [SerializeField] private Image[] edges;
    [SerializeField] private Image marker;
    [SerializeField] private bool alwaysVisible, distinguishFocus, underlineOnly;
    private bool emphasized, selected, hovered;

    public void Configure(bool showFrame = false, bool distinguishFocus = false, bool underlineOnly = false, bool showMarker = false)
    {
        alwaysVisible = showFrame;
        this.distinguishFocus = distinguishFocus;
        this.underlineOnly = underlineOnly;
        if (showMarker && marker == null)
        {
            var rect = FangUiCanvas.Rect("Selección", transform, new Vector2(0, .5f), new Vector2(.5f, .5f),
                new Vector2(8, 0), new Vector2(6, 6));
            rect.localRotation = Quaternion.Euler(0, 0, 45);
            marker = rect.gameObject.AddComponent<Image>();
            marker.raycastTarget = false;
        }
        if (frame == null)
        {
            frame = FangUiCanvas.Rect("Borde de foco", transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            FangUiCanvas.Stretch(frame);
            edges = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var edge = FangUiCanvas.Rect("Borde", frame, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                edge.anchorMin = i == 0 ? new Vector2(0, 1) : i == 1 ? Vector2.zero :
                    i == 2 ? Vector2.zero : new Vector2(1, 0);
                edge.anchorMax = i == 0 ? Vector2.one : i == 1 ? new Vector2(1, 0) :
                    i == 2 ? new Vector2(0, 1) : Vector2.one;
                edge.offsetMin = i == 0 ? new Vector2(0, -1) : i == 3 ? new Vector2(-1, 0) : Vector2.zero;
                edge.offsetMax = i == 1 ? new Vector2(0, 1) : i == 2 ? new Vector2(1, 0) : Vector2.zero;
                edges[i] = edge.gameObject.AddComponent<Image>();
                edges[i].raycastTarget = false;
            }
        }
        Refresh();
    }

    public void Emphasize(bool value) { emphasized = value; Refresh(); }
    private void OnDisable()
    {
        if (pulse != null) { StopCoroutine(pulse); pulse = null; transform.localScale = initialScale; }
        held = false;
        selected = hovered = false;
        Refresh();
    }
    public void OnSelect(BaseEventData e) { selected = true; Refresh(); }
    public void OnDeselect(BaseEventData e) { selected = false; Refresh(); }
    public void OnPointerEnter(PointerEventData e) { hovered = true; Refresh(); }
    public void OnPointerExit(PointerEventData e) { hovered = false; Refresh(); }

    private void Refresh()
    {
        if (frame == null || edges == null) return;
        bool lit = emphasized || selected || hovered;
        bool entering = lit && !frame.gameObject.activeSelf;
        frame.gameObject.SetActive(lit || alwaysVisible);
        Color color = distinguishFocus && !emphasized && (selected || hovered) ? FangUiCanvas.Theme.focus :
            lit ? FangUiCanvas.Theme.gold : new Color(.65f, .58f, .42f, .35f);
        if (marker != null)
        {
            marker.enabled = emphasized || selected;
            marker.color = color;
        }
        for (int i = 0; i < edges.Length; i++)
        {
            edges[i].color = color;
            if (entering && isActiveAndEnabled && focusSeconds > 0)
            {
                edges[i].canvasRenderer.SetAlpha(0);
                edges[i].CrossFadeAlpha(1, focusSeconds, true);
            }
            edges[i].enabled = !underlineOnly || i == 1;
        }
    }

    public bool UnderlineOnly => underlineOnly;
}
