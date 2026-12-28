using System;
using UnityEngine;

public enum QuestObjectiveType { Collect, Unlock, Talk, Defeat, SolvePuzzle, Reach }

[Serializable]
public class QuestObjective
{
    public QuestObjectiveType type;
    public string targetId;
    [TextArea(2, 4)] public string description;
    [Tooltip("Cantidad para Collect, Talk y Defeat. Unlock, SolvePuzzle y Reach se completan una vez.")]
    [Min(1)] public int required = 1;
    [Tooltip("Los objetivos consecutivos de eventos con el mismo grupo se pueden completar en cualquier orden.")]
    public string parallelGroup;
    public int Required => type == QuestObjectiveType.Unlock || type == QuestObjectiveType.SolvePuzzle ||
        type == QuestObjectiveType.Reach ? 1 : Mathf.Max(1, required);
}

[CreateAssetMenu(menuName = "RPG/Quests/Quest", fileName = "Quest")]
public class QuestDefinition : ScriptableObject
{
    public string questId;
    public string displayName;
    [TextArea(3, 6)] public string description;
    public QuestObjective[] objectives = Array.Empty<QuestObjective>();
    [Header("Recompensas al completar")]
    public QuestItemReward[] itemRewards = Array.Empty<QuestItemReward>();
    [Tooltip("Indicadores narrativos que se activan al completar la misión.")]
    public string[] completionFlags = Array.Empty<string>();
}

[Serializable]
public class QuestItemReward
{
    public WorldItemDefinition item;
    [Min(1)] public int amount = 1;
}
