using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ventanas de exploración. Los datos y las reglas permanecen en sus sistemas.
public sealed class FangJournalView
{
    private readonly RectTransform canvas;
    private RectTransform modal, panel, tracker, notice;
    private TextMeshProUGUI trackerText, noticeText;
    private ScrollRect listScroll;
    private Button preferredFocus;
    private Button shortcut;

    public void SetShortcut(bool visible, Action open)
    {
        if (visible && shortcut == null)
        {
            shortcut = UnityEngine.Object.Instantiate(Resources.Load<Button>("UI/FangTheme/Prefabs/JournalTouch"), canvas, false);
            shortcut.gameObject.AddComponent<FangUiAccess>();
            shortcut.navigation = new Navigation { mode = Navigation.Mode.None };
            shortcut.onClick.AddListener(() => open());
        }
        if (shortcut != null && shortcut.gameObject.activeSelf != visible) shortcut.gameObject.SetActive(visible);
    }
    private float savedScroll = 1;
    private readonly Action<bool> changeTab;
    private readonly Action<string> select;
    private readonly Action track, close, requestLoad, confirmLoad, cancelLoad;

    public FangJournalView(Transform owner, Action<bool> changeTab, Action<string> select,
        Action track, Action close, Action requestLoad, Action confirmLoad, Action cancelLoad)
    {
        this.changeTab = changeTab; this.select = select; this.track = track; this.close = close;
        this.requestLoad = requestLoad; this.confirmLoad = confirmLoad; this.cancelLoad = cancelLoad;
        canvas = FangUiCanvas.Canvas(owner, "Diario de viaje", 65);
    }

    private static void Remove(RectTransform rect)
    {
        if (rect == null) return;
        rect.gameObject.SetActive(false);
        UnityEngine.Object.Destroy(rect.gameObject);
    }

    public void Hide()
    {
        if (modal != null && modal.TryGetComponent<FangUiMotion>(out var motion) && motion.isActiveAndEnabled)
            motion.Close(true);
        else Remove(modal);
        modal = panel = null; listScroll = null; savedScroll = 1;
    }

    public void Show(bool inventory, string selected, bool confirming, bool keepScroll)
    {
        savedScroll = keepScroll && listScroll != null ? listScroll.verticalNormalizedPosition : 1;
        preferredFocus = null;
        bool refreshing = modal != null;
        Remove(modal);
        var v = UnityEngine.Object.Instantiate(Resources.Load<FangJournalPanel>(
            "UI/FangTheme/Prefabs/" + (inventory ? "InventoryPanel" : "QuestJournal")), canvas, false);
        modal = (RectTransform)v.transform;
        if (refreshing && modal.TryGetComponent<FangUiMotion>(out var motion)) motion.FinishEntry();
        FangUiCanvas.Stretch(modal);
        panel = v.window;
        foreach (var b in new[] { v.quests, v.items, v.load, v.confirm, v.cancel })
            FangUiSizing.Increase(b, 48);
        FangUiSizing.Increase(v.close, 56);
        FangUiSizing.Increase(v.track, 48);
        if (FangUiSizing.Touch) v.close.GetComponentInChildren<TMP_Text>().text = "Cerrar";
        if (FangUiSizing.Compact)
        {
            v.description.fontSize = Mathf.Max(18, v.description.fontSize);
            if (v.track != null) ((RectTransform)v.entry.transform).sizeDelta += Vector2.up * 6;
        }
        panel.gameObject.AddComponent<FangUiFit>().Configure(false, v.safeMargin);
        v.quests.onClick.AddListener(() => changeTab(false));
        v.items.onClick.AddListener(() => changeTab(true));
        v.close.onClick.AddListener(() => close());
        FangUiCanvas.Emphasize(inventory ? v.items : v.quests, true);
        bool hasSave = SaveService.HasSave;
        v.load.gameObject.SetActive(hasSave && !confirming);
        v.confirm.gameObject.SetActive(hasSave && confirming);
        v.cancel.gameObject.SetActive(hasSave && confirming);
        v.load.onClick.AddListener(() => requestLoad());
        v.confirm.onClick.AddListener(() => confirmLoad());
        v.cancel.onClick.AddListener(() => cancelLoad());
        if (hasSave && confirming) preferredFocus = v.confirm;
        listScroll = v.list;
        v.detail.gameObject.SetActive(false);
        int count = 0;
        if (inventory)
        {
            foreach (var pair in ExplorationInventory.Items)
            {
                var item = pair.Key;
                if (item == null) continue;
                bool active = selected == item.itemId;
                var entry = Entry(v, count++, item.itemId, active);
                entry.title.text = item.displayName;
                entry.subtitle.text = "×" + pair.Value;
                SetIcon(entry.icon, item.icon);
                if (!active) continue;
                v.detail.gameObject.SetActive(true);
                SetIcon(v.icon, item.icon);
                v.title.text = item.displayName;
                v.subtitle.text = "Cantidad · " + pair.Value;
                Fit(v.body, Description(v, item.description));
            }
            if (count == 0) v.footer.text = "Inventario vacío";
        }
        else
        {
            foreach (var quest in QuestJournal.Definitions)
            {
                var state = NarrativeProgress.GetQuest(quest.questId);
                if (state == NarrativeProgress.QuestStatus.Inactive) continue;
                bool active = selected == quest.questId;
                bool done = state == NarrativeProgress.QuestStatus.Completed;
                bool tracked = QuestJournal.Tracked == quest.questId;
                var entry = Entry(v, count++, quest.questId, active);
                entry.title.text = quest.displayName;
                entry.subtitle.text = (done ? "Completada" : "En curso") + (tracked ? " · Seguida" : "");
                if (active) DrawQuest(v, quest, done, tracked);
            }
            v.footer.text = "Misiones · " + count;
        }
        v.empty.gameObject.SetActive(count == 0);
        var template = (RectTransform)v.entry.transform;
        int rows = Mathf.CeilToInt(count / (float)v.columns);
        Fit(v.list, rows * (template.sizeDelta.y + v.spacing.y) - template.anchoredPosition.y);
        v.entry.gameObject.SetActive(false);
        listScroll.verticalNormalizedPosition = savedScroll;
        FangUiCanvas.Focus(preferredFocus != null ? preferredFocus : inventory ? v.items : v.quests);
    }

    private FangJournalEntry Entry(FangJournalPanel v, int index, string id, bool active)
    {
        var button = UnityEngine.Object.Instantiate(v.entry, v.list.content, false);
        var r = (RectTransform)button.transform;
        r.anchoredPosition += Vector2.Scale(r.sizeDelta + v.spacing, new Vector2(index % v.columns, -(index / v.columns)));
        button.onClick.AddListener(() => select(id));
        FangUiCanvas.Emphasize(button, active);
        if (active && preferredFocus == null) preferredFocus = button;
        return button.GetComponent<FangJournalEntry>();
    }

    private static void Fit(ScrollRect scroll, float height)
    {
        float viewport = ((RectTransform)scroll.transform).sizeDelta.y;
        scroll.content.sizeDelta = new Vector2(scroll.content.sizeDelta.x, Mathf.Max(viewport, height));
        scroll.vertical = height > viewport;
    }

    private static float Description(FangJournalPanel v, string value)
    {
        v.description.text = value ?? "";
        var r = v.description.rectTransform;
        float extra = Mathf.Max(0, v.description.preferredHeight + 10 - r.sizeDelta.y);
        r.sizeDelta += Vector2.up * extra;
        return r.sizeDelta.y - r.anchoredPosition.y;
    }

    private void DrawQuest(FangJournalPanel v, QuestDefinition quest, bool done, bool tracked)
    {
        v.detail.gameObject.SetActive(true);
        v.title.text = quest.displayName;
        v.subtitle.text = done ? "COMPLETADA" : "EN CURSO";
        float extra = Description(v, quest.description) + v.objectives.rectTransform.anchoredPosition.y;
        extra = Mathf.Max(0, extra);
        v.objectives.rectTransform.anchoredPosition += Vector2.down * extra;
        float y = extra;
        for (int i = 0; i < (quest.objectives?.Length ?? 0); i++)
        {
            var objective = quest.objectives[i];
            if (objective == null) continue;
            bool complete = done || QuestJournal.IsObjectiveComplete(quest.questId, i);
            var label = UnityEngine.Object.Instantiate(v.objective, v.body.content, false);
            label.text = (complete ? "Hecho · " : "Pendiente · ") + objective.description;
            if (complete) label.color = FangUiCanvas.Theme.health;
            var r = label.rectTransform;
            r.anchoredPosition += Vector2.down * y;
            r.sizeDelta = new Vector2(r.sizeDelta.x, Mathf.Max(r.sizeDelta.y, label.preferredHeight + 8));
            y += r.sizeDelta.y;
        }
        v.objective.gameObject.SetActive(false);
        var button = (RectTransform)v.track.transform;
        button.anchoredPosition += Vector2.down * (y - v.objective.rectTransform.sizeDelta.y);
        v.track.gameObject.SetActive(!done);
        v.track.GetComponentInChildren<TMP_Text>(true).text = tracked ? "En seguimiento" : "Seguir misión";
        v.track.onClick.AddListener(() => track());
        Fit(v.body, -button.anchoredPosition.y + (done ? 0 : button.sizeDelta.y) + 8);
    }

    private static void SetIcon(Image image, Sprite sprite)
    {
        if (sprite == null) return;
        image.sprite = sprite;
        image.color = Color.white;
    }

    public void SetNotice(string message)
    {
        if (notice == null && message != null)
        {
            notice = UnityEngine.Object.Instantiate(Resources.Load<RectTransform>("UI/FangTheme/Prefabs/JournalNotice"), canvas, false);
            noticeText = notice.GetComponentInChildren<TextMeshProUGUI>();
            notice.gameObject.AddComponent<FangUiAccess>();
        }
        if (notice != null) { notice.gameObject.SetActive(message != null); if (message != null) noticeText.text = message; }
    }

    public void SetTracker(string heading, string description)
    {
        if (tracker == null && heading != null)
        {
            tracker = UnityEngine.Object.Instantiate(Resources.Load<RectTransform>("UI/FangTheme/Prefabs/QuestTracker"), canvas, false);
            trackerText = tracker.GetComponentInChildren<TextMeshProUGUI>();
            tracker.gameObject.AddComponent<FangUiAccess>();
        }
        if (tracker != null)
        {
            tracker.gameObject.SetActive(heading != null);
            if (heading != null) trackerText.text = heading + "\n" + description;
        }
    }
}
