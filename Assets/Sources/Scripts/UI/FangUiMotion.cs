using UnityEngine;

// El bloqueo de entrada termina al cerrar, aunque la imagen siga desvaneciéndose.
[RequireComponent(typeof(CanvasGroup)), DisallowMultipleComponent]
public sealed class FangUiMotion : MonoBehaviour
{
    [Min(0)] public float enterSeconds = .18f, exitSeconds = .12f;
    [Range(0, 24)] public float slide = 8;
    private CanvasGroup group;
    private float start, elapsed;
    private bool closing, destroyAfter;
    [Min(0)] public float menuSeconds = .12f;
    private bool switching;
    public float Offset => closing ? 0 : slide * (1 - group.alpha);

    private void OnEnable()
    {
        group = GetComponent<CanvasGroup>();
        closing = false;
        switching = false;
        group.blocksRaycasts = group.interactable = true;
        elapsed = 0;
        group.alpha = enterSeconds > 0 ? 0 : 1;
    }

    public void FinishEntry()
    {
        if (!isActiveAndEnabled) return;
        group.alpha = 1;
        switching = false;
        elapsed = enterSeconds;
    }

    public void MenuTransition()
    {
        if (!isActiveAndEnabled || closing) return;
        switching = true;
        elapsed = 0;
        group.alpha = menuSeconds > 0 ? .65f : 1;
    }

    public void Close(bool destroy)
    {
        if (closing) return;
        closing = true;
        destroyAfter = destroy;
        group.blocksRaycasts = group.interactable = false;
        start = group.alpha;
        elapsed = 0;
    }

    private void Update()
    {
        float duration = closing ? exitSeconds : switching ? menuSeconds : enterSeconds;
        if (!closing && elapsed >= duration) return;
        elapsed += Time.unscaledDeltaTime;
        float t = duration > 0 ? Mathf.Clamp01(elapsed / duration) : 1;
        group.alpha = closing ? start * (1 - t * t) : 1 - (switching ? .35f : 1) * (1 - t) * (1 - t);
        if (closing && t >= 1)
        {
            gameObject.SetActive(false);
            if (destroyAfter) Destroy(gameObject);
        }
    }
}
