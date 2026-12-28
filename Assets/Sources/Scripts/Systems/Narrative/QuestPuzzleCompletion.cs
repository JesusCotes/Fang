using UnityEngine;

// Colocar en el puzle cuya señal indica que se ha resuelto.
public class QuestPuzzleCompletion : MonoBehaviour
{
    [PuzzleSignalId, SerializeField] private string signalId;
    [Tooltip("Identificador del puzle para el objetivo de misión.")]
    [SerializeField] private string puzzleId;
    private void OnEnable()
    {
        PuzzleSignalBus.Subscribe(signalId, OnSignal);
        if (PuzzleSignalBus.GetSignal(signalId)) OnSignal(true);
    }
    private void OnDisable() => PuzzleSignalBus.Unsubscribe(signalId, OnSignal);
    private void OnSignal(bool value)
    {
        if (!value || string.IsNullOrWhiteSpace(puzzleId)) return;
        NarrativeProgress.SetFlag("puzzle:" + puzzleId);
        QuestJournal.ReportEvent(QuestObjectiveType.SolvePuzzle, puzzleId, puzzleId);
    }
}
