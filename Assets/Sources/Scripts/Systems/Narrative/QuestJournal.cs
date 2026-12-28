using System.Collections.Generic;
using UnityEngine;

public static class QuestJournal
{
    private static Dictionary<string, QuestDefinition> definitions;
    private static readonly Dictionary<string, int> stages = new Dictionary<string, int>();
    private static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
    private static readonly Dictionary<string, HashSet<string>> events = new Dictionary<string, HashSet<string>>();
    private static string tracked;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetSession() { definitions = null; stages.Clear(); counts.Clear(); events.Clear(); tracked = null; }
    public static void Capture(SaveGameData data)
    {
        foreach (var pair in stages) data.stages.Add(new SaveInt(pair.Key, pair.Value));
        foreach (var pair in counts) data.counts.Add(new SaveInt(pair.Key, pair.Value));
        foreach (var pair in events)
            data.events.Add(new SaveStringList { key = pair.Key, values = new List<string>(pair.Value) });
        data.trackedQuest = tracked;
    }
    public static void Restore(SaveGameData data)
    {
        ResetSession();
        if (data.stages != null) foreach (var pair in data.stages) stages[pair.key] = pair.value;
        if (data.counts != null) foreach (var pair in data.counts) counts[pair.key] = pair.value;
        if (data.events != null) foreach (var pair in data.events) events[pair.key] = new HashSet<string>(pair.values);
        tracked = data.trackedQuest;
    }

    private static void Load()
    {
        if (definitions != null) return;
        definitions = new Dictionary<string, QuestDefinition>();
        foreach (var quest in Resources.LoadAll<QuestDefinition>("Quests"))
            if (!string.IsNullOrWhiteSpace(quest.questId))
            {
                if (definitions.ContainsKey(quest.questId)) Debug.LogWarning("Misión duplicada: " + quest.questId);
                else definitions.Add(quest.questId, quest);
            }
    }
    public static IEnumerable<QuestDefinition> Definitions { get { Load(); return definitions.Values; } }
    public static int Stage(string id) => stages.TryGetValue(id, out int n) ? n : 0;
    public static int Count(string id) => counts.TryGetValue(id, out int n) ? n : 0;
    public static string Tracked => tracked;
    public static void Track(string id)
    {
        if (!string.IsNullOrEmpty(id) && NarrativeProgress.GetQuest(id) == NarrativeProgress.QuestStatus.Active)
            tracked = id;
    }
    public static QuestDefinition Find(string id)
    {
        Load();
        return id != null && definitions.TryGetValue(id, out var quest) ? quest : null;
    }
    public static void Started(string id)
    {
        Load();
        if (!definitions.ContainsKey(id)) return;
        stages[id] = 0;
        counts[id] = 0;
        if (tracked == null) tracked = id;
        JournalNotice.Show("Misión iniciada: " + definitions[id].displayName);
        Reconcile(definitions[id]);
    }
    // occurrenceId identifica una instancia del enemigo o evento durante la sesión.
    public static void ReportEvent(QuestObjectiveType type, string targetId, string occurrenceId)
    {
        if (type != QuestObjectiveType.Defeat && type != QuestObjectiveType.SolvePuzzle && type != QuestObjectiveType.Reach) return;
        if (string.IsNullOrWhiteSpace(targetId) || string.IsNullOrWhiteSpace(occurrenceId)) return;
        string key = type + ":" + targetId;
        if (!events.TryGetValue(key, out var seen)) events[key] = seen = new HashSet<string>();
        if (!seen.Add(occurrenceId)) return;
        Report(type, targetId);
    }
    private static int EventCount(QuestObjectiveType type, string id) =>
        events.TryGetValue(type + ":" + id, out var seen) ? seen.Count : 0;
    private static bool IsEventObjective(QuestObjective objective) => objective != null &&
        (objective.type == QuestObjectiveType.Defeat || objective.type == QuestObjectiveType.SolvePuzzle ||
         objective.type == QuestObjectiveType.Reach);

    // Solo los eventos persistentes pueden formar grupos paralelos.
    private static int GroupEnd(QuestDefinition quest, int stage)
    {
        var first = quest.objectives[stage];
        if (!IsEventObjective(first) || string.IsNullOrWhiteSpace(first.parallelGroup)) return stage + 1;
        int end = stage + 1;
        while (end < quest.objectives.Length && IsEventObjective(quest.objectives[end]) &&
               quest.objectives[end].parallelGroup == first.parallelGroup) end++;
        return end;
    }

    public static bool IsObjectiveComplete(string id, int index)
    {
        var quest = Find(id);
        if (quest == null || quest.objectives == null || index < 0 || index >= quest.objectives.Length) return false;
        int stage = Stage(id);
        if (index < stage) return true;
        if (stage >= quest.objectives.Length || index >= GroupEnd(quest, stage)) return false;
        var objective = quest.objectives[index];
        return IsEventObjective(objective) &&
            EventCount(objective.type, objective.targetId) >= objective.Required;
    }

    public static string MissingObjective(string id, int requiredStage)
    {
        var quest = Find(id);
        if (quest == null) return null;
        if (NarrativeProgress.GetQuest(id) == NarrativeProgress.QuestStatus.Inactive)
            return "Acepta la misión «" + quest.displayName + "» para continuar.";
        int stage = Stage(id);
        if (stage >= requiredStage || quest.objectives == null || stage >= quest.objectives.Length) return null;
        var objective = quest.objectives[stage];
        return objective == null ? null : "Falta este objetivo: " + objective.description;
    }

    // Los eventos del grupo actual pueden llegar en cualquier orden.
    public static void Report(QuestObjectiveType type, string targetId)
    {
        if (string.IsNullOrWhiteSpace(targetId)) return;
        Load();
        foreach (var quest in definitions.Values)
        {
            if (NarrativeProgress.GetQuest(quest.questId) != NarrativeProgress.QuestStatus.Active) continue;
            int stage = Stage(quest.questId);
            if (quest.objectives == null || stage >= quest.objectives.Length) continue;
            int end = GroupEnd(quest, stage);
            for (int i = stage; i < end; i++)
            {
                var objective = quest.objectives[i];
                if (objective == null || objective.type != type || objective.targetId != targetId) continue;
                if (type == QuestObjectiveType.Talk)
                    counts[quest.questId] = Count(quest.questId) + 1;
                Reconcile(quest);
                break;
            }
        }
    }
    private static void Reconcile(QuestDefinition quest)
    {
        if (quest.objectives == null || quest.objectives.Length == 0) return;
        int stage = Stage(quest.questId);
        while (stage < quest.objectives.Length)
        {
            var objective = quest.objectives[stage];
            if (objective == null) break;
            int required = objective.Required;
            int count = objective.type == QuestObjectiveType.Collect ? ExplorationInventory.Count(objective.targetId)
                : objective.type == QuestObjectiveType.Unlock ? (NarrativeProgress.HasFlag("door:" + objective.targetId) ? 1 : 0)
                : objective.type == QuestObjectiveType.Talk ? Count(quest.questId)
                : EventCount(objective.type, objective.targetId);
            counts[quest.questId] = Mathf.Min(count, required);
            if (count < required) break;
            stage++;
            stages[quest.questId] = stage;
            counts[quest.questId] = 0;
            JournalNotice.Show("Objetivo completado: " + objective.description);
        }
        if (stage == quest.objectives.Length)
            NarrativeProgress.CompleteQuest(quest.questId);
    }
    public static void Completed(string id)
    {
        var quest = Find(id);
        if (quest == null) return;
        stages[id] = quest.objectives?.Length ?? 0;
        counts[id] = 0;
        if (tracked == id) tracked = null;
        JournalNotice.Show("Misión completada: " + quest.displayName);
        if (quest.itemRewards != null)
            foreach (var reward in quest.itemRewards)
            {
                if (reward == null || reward.item == null || reward.amount <= 0) continue;
                ExplorationInventory.Add(reward.item, reward.amount);
                JournalNotice.Show("Recompensa: " + reward.item.displayName + " x" + reward.amount);
            }
        if (quest.completionFlags != null)
            foreach (string flag in quest.completionFlags) NarrativeProgress.SetFlag(flag);
        if (tracked == null)
            foreach (var other in definitions.Values)
                if (NarrativeProgress.GetQuest(other.questId) == NarrativeProgress.QuestStatus.Active)
                { tracked = other.questId; break; }
    }
}
