using System.Collections.Generic;
using UnityEngine;

// Estado de sesión. El guardado en disco se incorporará en una fase posterior.
public static class NarrativeProgress
{
    public enum QuestStatus { Inactive, Active, Completed }
    private static readonly HashSet<string> flags = new HashSet<string>();
    private static readonly Dictionary<string, QuestStatus> quests = new Dictionary<string, QuestStatus>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetSession() { flags.Clear(); quests.Clear(); }
    public static void Capture(SaveGameData data)
    {
        data.flags = new List<string>(flags);
        foreach (var pair in quests) data.quests.Add(new SaveInt(pair.Key, (int)pair.Value));
    }
    public static void Restore(SaveGameData data)
    {
        ResetSession();
        if (data.flags != null) foreach (var flag in data.flags) SetFlag(flag);
        if (data.quests != null) foreach (var quest in data.quests) quests[quest.key] = (QuestStatus)quest.value;
    }

    public static bool HasFlag(string id) => !string.IsNullOrWhiteSpace(id) && flags.Contains(id);
    public static void SetFlag(string id) { if (!string.IsNullOrWhiteSpace(id)) flags.Add(id); }
    public static QuestStatus GetQuest(string id) =>
        !string.IsNullOrEmpty(id) && quests.TryGetValue(id, out var state) ? state : QuestStatus.Inactive;
    public static void StartQuest(string id)
    {
        if (!string.IsNullOrWhiteSpace(id) && GetQuest(id) == QuestStatus.Inactive)
        {
            quests[id] = QuestStatus.Active;
            QuestJournal.Started(id);
        }
    }
    public static void CompleteQuest(string id)
    {
        if (!string.IsNullOrWhiteSpace(id) && GetQuest(id) == QuestStatus.Active)
        {
            quests[id] = QuestStatus.Completed;
            QuestJournal.Completed(id);
        }
    }
}
