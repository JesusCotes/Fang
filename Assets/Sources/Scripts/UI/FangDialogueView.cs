using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Presentación de Ink y de las decisiones de reclutamiento.
public sealed class FangDialogueView
{
    private readonly RectTransform canvas;
    private RectTransform panel;
    private readonly List<Button> options = new List<Button>();
    private int focused;

    public FangDialogueView(Transform owner)
    {
        canvas = FangUiCanvas.Canvas(owner, "Conversación", 70);
    }

    public void Hide()
    {
        CompleteLine();
        if (panel != null && panel.TryGetComponent<FangUiMotion>(out var motion) && motion.isActiveAndEnabled)
            motion.Close(false);
        else canvas.gameObject.SetActive(false);
    }

    public void Show(string speaker, string line, IReadOnlyList<string> choices, Action<int> choose, Action advance, Sprite portraitSprite = null)
    {
        bool refreshing = panel != null && panel.gameObject.activeInHierarchy;
        canvas.gameObject.SetActive(true);
        if (panel != null) { panel.gameObject.SetActive(false); UnityEngine.Object.Destroy(panel.gameObject); }
        options.Clear();
        focused = 0;
        int count = choices?.Count ?? 0;
        var prefab = Resources.Load<FangConversationPanel>("UI/FangTheme/Prefabs/" +
            (count > 0 ? "DialogueChoices" : "DialoguePanel"));
        var view = UnityEngine.Object.Instantiate(prefab, canvas, false);
        panel = (RectTransform)view.transform;
        if (refreshing && panel.TryGetComponent<FangUiMotion>(out var motion)) motion.FinishEntry();
        view.speaker.text = speaker ?? "";
        view.initial.text = string.IsNullOrWhiteSpace(speaker) ? "?" : speaker.Trim().Substring(0, 1).ToUpperInvariant();
        view.initial.enabled = portraitSprite == null;
        view.portrait.sprite = portraitSprite;
        view.portrait.enabled = portraitSprite != null;
        view.line.text = line ?? "";
        var body = (RectTransform)view.body.transform;
        float height = Mathf.Max(body.sizeDelta.y, view.line.preferredHeight + 6);
        float extra = Mathf.Max(0, Mathf.Min(view.maxTextHeight, height) - body.sizeDelta.y);
        body.sizeDelta += Vector2.up * extra;
        view.line.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        view.body.content.sizeDelta = new Vector2(view.body.content.sizeDelta.x, height);
        view.body.vertical = height > body.sizeDelta.y;
        if (count == 0)
        {
            var nextRect = (RectTransform)view.next.transform;
            float grow = Mathf.Max(0, FangUiSizing.HitHeight - nextRect.sizeDelta.y);
            nextRect.sizeDelta += Vector2.up * grow;
            if (FangUiSizing.Touch) view.hint.text = "Toca Continuar";
            view.next.GetComponent<RectTransform>().anchoredPosition += Vector2.down * extra;
            view.hint.rectTransform.anchoredPosition += Vector2.down * extra;
            extra += grow;
            view.next.onClick.AddListener(() => advance?.Invoke());
            FangUiCanvas.Emphasize(view.next, true);
            view.Reveal();
        }
        else
        {
            var list = (RectTransform)view.choices.transform;
            list.anchoredPosition += Vector2.down * extra;
            float y = 0, visible = 0;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var button = UnityEngine.Object.Instantiate(view.option, view.choices.content, false);
                var label = button.GetComponentInChildren<TMP_Text>();
                label.text = choices[i];
                var r = (RectTransform)button.transform;
                r.anchoredPosition += Vector2.down * y;
                r.sizeDelta = new Vector2(r.sizeDelta.x, Mathf.Max(FangUiSizing.HitHeight, r.sizeDelta.y, label.preferredHeight + 8));
                button.onClick.AddListener(() => choose?.Invoke(index));
                options.Add(button);
                y += r.sizeDelta.y + view.gap;
                if (i < view.visibleChoices) visible = y;
            }
            view.option.gameObject.SetActive(false);
            extra += visible - list.sizeDelta.y;
            list.sizeDelta = new Vector2(list.sizeDelta.x, visible);
            view.choices.content.sizeDelta = new Vector2(list.sizeDelta.x, y);
            view.choices.vertical = y > visible;
            Select(0);
        }
        panel.sizeDelta += Vector2.up * extra;
        panel.gameObject.AddComponent<FangUiFit>().Configure(true, panel.anchoredPosition.y);
    }

    public void Move(int delta)
    {
        if (options.Count > 0) Select((focused + delta + options.Count) % options.Count);
    }

    public int Focused => focused;
    public bool CompleteLine() => panel != null && panel.GetComponent<FangConversationPanel>().Complete();

    private void Select(int index)
    {
        focused = index;
        for (int i = 0; i < options.Count; i++) FangUiCanvas.Emphasize(options[i], i == index);
        var scroll = options[index].GetComponentInParent<ScrollRect>();
        if (!scroll.vertical) return;
        var item = (RectTransform)options[index].transform;
        float top = -item.anchoredPosition.y;
        float bottom = top + item.sizeDelta.y;
        float offset = scroll.content.anchoredPosition.y;
        float height = ((RectTransform)scroll.transform).sizeDelta.y;
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.up * Mathf.Clamp(offset, Mathf.Max(0, bottom - height), top);
    }
}
