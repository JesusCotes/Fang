using UnityEngine;

public class KeyDoorInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string doorId;
    [SerializeField] private WorldItemDefinition key;
    [SerializeField] private bool consumeKey;
    [SerializeField] private Door door;
    private void Start()
    {
        if (door != null && NarrativeProgress.HasFlag("door:" + doorId)) door.UnlockWithKey();
    }
    public bool CanInteract(BaseCharacter character) => door != null && door.CanUnlockWithKey && key != null &&
        !string.IsNullOrWhiteSpace(doorId) && !NarrativeProgress.HasFlag("door:" + doorId);
    public string GetPrompt() => "Abrir puerta";
    public void Interact(BaseCharacter character)
    {
        if (!CanInteract(character)) return;
        if (ExplorationInventory.Count(key.itemId) == 0)
        {
            JournalNotice.Show("Necesitas " + key.displayName);
            return;
        }
        if (consumeKey && !ExplorationInventory.Remove(key.itemId)) return;
        door.UnlockWithKey();
        if (!door.IsOpen) return;
        NarrativeProgress.SetFlag("door:" + doorId);
        QuestJournal.Report(QuestObjectiveType.Unlock, doorId);
        JournalNotice.Show("Puerta abierta");
    }
}
