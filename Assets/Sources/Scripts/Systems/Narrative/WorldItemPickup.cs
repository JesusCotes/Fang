using UnityEngine;

public class WorldItemPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private string pickupId;
    [SerializeField] private WorldItemDefinition item;
    private void OnEnable()
    {
        if (!string.IsNullOrWhiteSpace(pickupId) && NarrativeProgress.HasFlag("pickup:" + pickupId))
            gameObject.SetActive(false);
    }
    public bool CanInteract(BaseCharacter character) =>
        item != null && !string.IsNullOrWhiteSpace(item.itemId) && !string.IsNullOrWhiteSpace(pickupId) &&
        !NarrativeProgress.HasFlag("pickup:" + pickupId);
    public string GetPrompt() => item != null ? "Tomar " + item.displayName : "Tomar";
    public void Interact(BaseCharacter character)
    {
        if (!CanInteract(character)) return;
        NarrativeProgress.SetFlag("pickup:" + pickupId);
        ExplorationInventory.Add(item);
        JournalNotice.Show("Obtenido: " + item.displayName);
        gameObject.SetActive(false);
    }
}
