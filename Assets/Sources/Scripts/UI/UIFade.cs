using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class UIFade : Singleton<UIFade>
{
    [SerializeField] private Image fadeScreen;
    [SerializeField] private float fadeDuration = 1f;

    private GameObject overlay;
    private Image curtain;
    private Coroutine fadeRoutine;

    public bool IsBlack => curtain != null && curtain.color.a >= .999f;
    public bool IsClear => curtain == null || curtain.color.a <= .001f;

    protected override void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        base.Awake();

        // La cortina tiene su propio Canvas persistente y cubre toda la pantalla.
        if (fadeScreen != null) fadeScreen.enabled = false;
        overlay = new GameObject("Scene Fade Overlay", typeof(RectTransform), typeof(Canvas));
        DontDestroyOnLoad(overlay);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;

        var image = new GameObject("Black Curtain", typeof(RectTransform), typeof(Image));
        image.transform.SetParent(overlay.transform, false);
        var rect = image.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        curtain = image.GetComponent<Image>();
        curtain.color = new Color(0, 0, 0, 0);
        curtain.raycastTarget = false;
    }

    public void FadeToBlack() => StartFade(1);
    public void FadeToClear() => StartFade(0);

    private void StartFade(float target)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        if (curtain == null) return;
        fadeRoutine = StartCoroutine(FadeRoutine(target));
    }

    private IEnumerator FadeRoutine(float target)
    {
        float duration = fadeDuration > 0 ? fadeDuration : 1f;
        float startingAlpha = curtain.color.a;
        float elapsed = 0f;

        while (curtain != null && elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            var color = curtain.color;
            color.a = Mathf.Lerp(startingAlpha, target, progress);
            curtain.color = color;
            yield return null;
        }

        if (curtain != null)
        {
            var color = curtain.color;
            color.a = target;
            curtain.color = color;
        }
        fadeRoutine = null;
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay);
    }
}