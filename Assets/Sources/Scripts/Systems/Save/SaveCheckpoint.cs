using UnityEngine;

// Punto de guardado manual en el mundo de exploración.
public class SaveCheckpoint : MonoBehaviour, IInteractable
{
    public bool CanInteract(BaseCharacter character) =>
        character != null && character == BaseCharacter.PlayerInstance && !SaveService.IsLoading &&
        GameManager.Instance != null && GameManager.Instance.currentState == GameState.Exploration;

    public string GetPrompt() => "Guardar partida";

    public void Interact(BaseCharacter character)
    {
        if (CanInteract(character)) SaveService.SaveCheckpoint();
    }
}
