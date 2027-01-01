using System.Collections.Generic;
using UnityEngine;

public class JournalNotice : MonoBehaviour
{
    private static JournalNotice instance;
    private readonly Queue<string> notices = new Queue<string>();
    private string notice, selected, trackerKey;
    private float until;
    private bool open, inventoryTab, confirmLoad;
    private FangJournalView view;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => instance = null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() => Ensure();
    private static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("QuestJournalUI");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<JournalNotice>();
    }
    public static void Show(string message)
    {
        if (!Application.isPlaying || string.IsNullOrEmpty(message)) return;
        Ensure();
        instance.notices.Enqueue(message);
    }

    private void EnsureView()
    {
        if (view != null) return;
        view = new FangJournalView(transform, ChangeTab, Select, Track, Close,
            () => { confirmLoad = true; Render(true); },
            () => { confirmLoad = false; SaveService.LoadLast(); },
            () => { confirmLoad = false; Render(true); });
    }

    private void Update()
    {
        if (notice != null && Time.unscaledTime >= until) notice = null;
        if (notice == null && notices.Count > 0)
        {
            notice = notices.Dequeue();
            until = Time.unscaledTime + 2.5f;
        }
        if (GameManager.Instance == null) return;
        if (open && (GameManager.Instance.currentState != GameState.Menu || SaveService.IsLoading))
        { open = false; confirmLoad = false; view?.Hide(); }
        if (Input.GetKeyDown(KeyCode.J) || (open && Input.GetKeyDown(KeyCode.Escape)))
        {
            if (open) Close();
            else OpenJournal();
        }
        bool tracking = !open && GameManager.Instance.currentState == GameState.Exploration;
        bool showShortcut = tracking && FangUiSizing.Touch && !SaveService.IsLoading &&
            (SceneManagement.Instance == null || !SceneManagement.Instance.IsTransitioning);
        if (showShortcut) EnsureView();
        view?.SetShortcut(showShortcut, () => OpenJournal());
        var quest = tracking ? QuestJournal.Find(QuestJournal.Tracked) : null;
        string heading = null, description = null;
        if (quest != null && quest.objectives != null)
        {
            int stage = QuestJournal.Stage(quest.questId);
            if (stage < quest.objectives.Length && quest.objectives[stage] != null)
            {
                var objective = quest.objectives[stage];
                heading = "MISIÓN · " + quest.displayName;
                description = objective.description + (objective.Required > 1
                    ? $" ({QuestJournal.Count(quest.questId)}/{objective.Required})" : "");
            }
        }
        if (notice != null || heading != null) EnsureView();
        view?.SetNotice(open ? null : notice);
        string key = heading + "\n" + description;
        if (key != trackerKey) { trackerKey = key; view?.SetTracker(heading, description); }
    }

    public void OpenJournal(bool showInventory = false)
    {
        if (open || GameManager.Instance == null || GameManager.Instance.currentState != GameState.Exploration ||
            SaveService.IsLoading || (SceneManagement.Instance != null && SceneManagement.Instance.IsTransitioning)) return;
        open = true;
        inventoryTab = showInventory;
        confirmLoad = false;
        selected = null;
        GameManager.Instance.ChangeState(GameState.Menu);
        Render(false);
    }

    private void ChangeTab(bool inventory)
    {
        if (inventoryTab == inventory) return;
        inventoryTab = inventory;
        selected = null;
        confirmLoad = false;
        Render(false);
    }
    private void Select(string id) { selected = id; Render(true); }
    private void Track()
    {
        if (selected != null) QuestJournal.Track(selected);
        Render(true);
    }
    private void Render(bool keepScroll)
    {
        EnsureView();
        if (selected == null)
        {
            if (inventoryTab)
            {
                foreach (var item in ExplorationInventory.Items)
                    if (item.Key != null) { selected = item.Key.itemId; break; }
            }
            else
            {
                foreach (var quest in QuestJournal.Definitions)
                    if (NarrativeProgress.GetQuest(quest.questId) != NarrativeProgress.QuestStatus.Inactive)
                    { selected = quest.questId; break; }
            }
        }
        view.Show(inventoryTab, selected, confirmLoad, keepScroll);
    }
    private void Close()
    {
        open = false;
        confirmLoad = false;
        view?.Hide();
        if (GameManager.Instance != null && GameManager.Instance.currentState == GameState.Menu)
            GameManager.Instance.ChangeState(GameState.Exploration);
    }
    private void OnDestroy()
    {
        if (instance != this) return;
        if (open) Close();
        instance = null;
    }
}
