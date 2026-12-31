using System.Collections.Generic;
using UnityEngine;

public class JournalNotice : MonoBehaviour
{
    private static JournalNotice instance;
    private readonly Queue<string> notices = new Queue<string>();
    private string notice, selected;
    private float until;
    private bool open, inventoryTab, confirmLoad;
    private Vector2 listScroll, detailScroll;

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
        { open = false; confirmLoad = false; }
        if (!Input.GetKeyDown(KeyCode.J) && !(open && Input.GetKeyDown(KeyCode.Escape))) return;
        if (open) Close();
        else if (GameManager.Instance.currentState == GameState.Exploration && !SaveService.IsLoading &&
            (SceneManagement.Instance == null || !SceneManagement.Instance.IsTransitioning))
        {
            open = true;
            inventoryTab = false;
            Select(null);
            GameManager.Instance.ChangeState(GameState.Menu);
        }
    }
    private void Close()
    {
        open = false;
        confirmLoad = false;
        if (GameManager.Instance != null && GameManager.Instance.currentState == GameState.Menu)
            GameManager.Instance.ChangeState(GameState.Exploration);
    }
    private void OnDestroy()
    {
        if (instance != this) return;
        if (open) Close();
        instance = null;
    }
    private void Select(string id)
    {
        selected = id;
        detailScroll = Vector2.zero;
    }
    private void OnGUI()
    {
        bool tracker = !open && GameManager.Instance != null &&
            GameManager.Instance.currentState == GameState.Exploration && QuestJournal.Tracked != null;
        if (!open && notice == null && !tracker) return;
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        if (scale <= 0) return;
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float w = Screen.width / scale, h = Screen.height / scale;
        if (open) DrawJournal(w, h);
        else
        {
            if (notice != null)
            {
                float width = Mathf.Min(560, w - 40);
                float x = (w - width) * .5f;
                RpgGuiTheme.Panel(new Rect(x, 16, width, 46));
                GUI.Label(new Rect(x + 14, 23, width - 28, 34), notice, RpgGuiTheme.Body);
            }
            if (tracker) DrawTracker(w, notice != null ? 74 : 20);
        }
        GUI.matrix = previous;
    }
    private static void DrawTracker(float width, float y)
    {
        var quest = QuestJournal.Find(QuestJournal.Tracked);
        if (quest == null || quest.objectives == null) return;
        int stage = QuestJournal.Stage(quest.questId);
        if (stage >= quest.objectives.Length || quest.objectives[stage] == null) return;
        var objective = quest.objectives[stage];
        string progress = objective.Required > 1 ? " (" + QuestJournal.Count(quest.questId) + "/" + objective.Required + ")" : "";
        string label = objective.description + progress;
        float bodyHeight = RpgGuiTheme.Body.CalcHeight(new GUIContent(label), 272);
        float x = width - 316;
        RpgGuiTheme.Panel(new Rect(x, y, 296, 48 + bodyHeight));
        GUI.Label(new Rect(x + 12, y + 6, 272, 19), "MISIÓN · " + quest.displayName, RpgGuiTheme.Small);
        GUI.Label(new Rect(x + 12, y + 25, 272, bodyHeight + 4), label, RpgGuiTheme.Body);
    }
    private void DrawJournal(float w, float h)
    {
        RpgGuiTheme.Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, .40f));
        float width = 860, height = 486, x = (w - width) * .5f, y = (h - height) * .5f;
        RpgGuiTheme.Panel(new Rect(x, y, width, height));
        GUI.Label(new Rect(x + 22, y + 7, 300, 19), "EXPLORACIÓN", RpgGuiTheme.Small);
        GUI.Label(new Rect(x + 22, y + 24, 480, 38), "Diario de viaje", RpgGuiTheme.Title);
        GUI.Label(new Rect(x + width - 190, y + 22, 168, 30), "J / Esc · Cerrar", RpgGuiTheme.Small);
        RpgGuiTheme.Fill(new Rect(x + 22, y + 65, width - 44, 1), RpgGuiTheme.Edge);
        if (GUI.Button(new Rect(x + 22, y + 74, 144, 32), "Misiones", inventoryTab ? RpgGuiTheme.Button : RpgGuiTheme.Selected) && inventoryTab)
        { inventoryTab = false; Select(null); listScroll = Vector2.zero; }
        if (GUI.Button(new Rect(x + 172, y + 74, 144, 32), "Objetos", inventoryTab ? RpgGuiTheme.Selected : RpgGuiTheme.Button) && !inventoryTab)
        { inventoryTab = true; Select(null); listScroll = Vector2.zero; }
        if (SaveService.HasSave)
        {
            if (!confirmLoad && GUI.Button(new Rect(x + 666, y + 74, 172, 32), "Cargar partida", RpgGuiTheme.Button))
                confirmLoad = true;
            if (confirmLoad)
            {
                if (GUI.Button(new Rect(x + 600, y + 74, 116, 32), "Confirmar", RpgGuiTheme.Selected))
                { confirmLoad = false; SaveService.LoadLast(); }
                if (GUI.Button(new Rect(x + 722, y + 74, 116, 32), "Cancelar", RpgGuiTheme.Button)) confirmLoad = false;
            }
        }
        Rect list = new Rect(x + 22, y + 120, 246, 342);
        Rect detail = new Rect(x + 286, y + 120, 552, 342);
        RpgGuiTheme.Fill(new Rect(x + 276, y + 120, 1, 342), RpgGuiTheme.Edge);
        if (inventoryTab) DrawItems(list, detail); else DrawQuests(list, detail);
    }
    private void DrawQuests(Rect list, Rect detail)
    {
        var visible = new List<QuestDefinition>();
        foreach (var quest in QuestJournal.Definitions)
            if (NarrativeProgress.GetQuest(quest.questId) != NarrativeProgress.QuestStatus.Inactive) visible.Add(quest);
        if (selected == null && visible.Count > 0) Select(visible[0].questId);
        listScroll = RpgGuiTheme.BeginScroll(list, listScroll, new Rect(0, 0, 224, Mathf.Max(1, visible.Count * 42)));
        for (int i = 0; i < visible.Count; i++)
        {
            var quest = visible[i];
            string prefix = QuestJournal.Tracked == quest.questId ? "• " : "";
            if (GUI.Button(new Rect(0, i * 42, 222, 37), prefix + quest.displayName,
                selected == quest.questId ? RpgGuiTheme.Selected : RpgGuiTheme.Button)) Select(quest.questId);
        }
        if (visible.Count == 0) GUI.Label(new Rect(4, 4, 215, 60), "Aún no tienes misiones.", RpgGuiTheme.Small);
        GUI.EndScrollView();
        foreach (var quest in visible)
        {
            if (quest.questId != selected) continue;
            bool complete = NarrativeProgress.GetQuest(quest.questId) == NarrativeProgress.QuestStatus.Completed;
            GUI.Label(new Rect(detail.x, detail.y, detail.width, 38), quest.displayName, RpgGuiTheme.Title);
            if (!complete && GUI.Button(new Rect(detail.x, detail.y + 40, 174, 30),
                QuestJournal.Tracked == quest.questId ? "En seguimiento" : "Seguir misión", RpgGuiTheme.Selected))
                QuestJournal.Track(quest.questId);
            float top = detail.y + (complete ? 42 : 76);
            Rect viewport = new Rect(detail.x, top, detail.width, detail.y + detail.height - top);
            float width = detail.width - 24;
            float descHeight = RpgGuiTheme.Body.CalcHeight(new GUIContent(quest.description), width);
            float total = descHeight + 42;
            if (quest.objectives != null)
                foreach (var obj in quest.objectives)
                    if (obj != null) total += Mathf.Max(34, RpgGuiTheme.Body.CalcHeight(new GUIContent(obj.description), width - 38) + 12);
            detailScroll = RpgGuiTheme.BeginScroll(viewport, detailScroll, new Rect(0, 0, width, total));
            GUI.Label(new Rect(0, 0, width, descHeight + 4), quest.description, RpgGuiTheme.Body);
            GUI.Label(new Rect(0, descHeight + 8, width, 24), complete ? "COMPLETADA" : "OBJETIVOS", RpgGuiTheme.Heading);
            float y = descHeight + 38;
            if (quest.objectives != null)
                for (int i = 0; i < quest.objectives.Length; i++)
                {
                    var obj = quest.objectives[i];
                    if (obj == null) continue;
                    bool done = complete || QuestJournal.IsObjectiveComplete(quest.questId, i);
                    float row = Mathf.Max(34, RpgGuiTheme.Body.CalcHeight(new GUIContent(obj.description), width - 38) + 12);
                    RpgGuiTheme.Fill(new Rect(0, y + 3, 25, 25), done ? RpgGuiTheme.Teal : RpgGuiTheme.Edge);
                    GUI.Label(new Rect(32, y + 2, width - 38, row), (i + 1) + ". " + obj.description,
                        done ? RpgGuiTheme.Small : RpgGuiTheme.Body);
                    if (done) GUI.Label(new Rect(0, y + 3, 25, 25), "OK", RpgGuiTheme.Badge);
                    y += row;
                }
            GUI.EndScrollView();
            return;
        }
    }
    private void DrawItems(Rect list, Rect detail)
    {
        var items = new List<KeyValuePair<WorldItemDefinition, int>>(ExplorationInventory.Items);
        if (selected == null && items.Count > 0) Select(items[0].Key.itemId);
        listScroll = RpgGuiTheme.BeginScroll(list, listScroll, new Rect(0, 0, 224, Mathf.Max(1, items.Count * 46)));
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (GUI.Button(new Rect(0, i * 46, 222, 41), "       " + item.Key.displayName + " ×" + item.Value,
                selected == item.Key.itemId ? RpgGuiTheme.Selected : RpgGuiTheme.Button)) Select(item.Key.itemId);
            RpgGuiTheme.Icon(new Rect(8, i * 46 + 5, 30, 30), item.Key.icon);
        }
        if (items.Count == 0) GUI.Label(new Rect(4, 4, 215, 60), "No tienes objetos.", RpgGuiTheme.Small);
        GUI.EndScrollView();
        foreach (var item in items)
        {
            if (item.Key.itemId != selected) continue;
            RpgGuiTheme.Fill(new Rect(detail.x, detail.y, 76, 76), RpgGuiTheme.Surface);
            RpgGuiTheme.Icon(new Rect(detail.x + 6, detail.y + 6, 64, 64), item.Key.icon);
            GUI.Label(new Rect(detail.x + 90, detail.y + 4, detail.width - 90, 40), item.Key.displayName, RpgGuiTheme.Title);
            GUI.Label(new Rect(detail.x + 90, detail.y + 45, detail.width - 90, 24), "Cantidad · " + item.Value, RpgGuiTheme.Small);
            RpgGuiTheme.Fill(new Rect(detail.x, detail.y + 88, detail.width, 1), RpgGuiTheme.Edge);
            GUI.Label(new Rect(detail.x, detail.y + 100, detail.width, detail.height - 100), item.Key.description, RpgGuiTheme.Body);
            return;
        }
    }
}
