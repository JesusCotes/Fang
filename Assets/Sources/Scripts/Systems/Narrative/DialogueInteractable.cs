using Ink.UnityIntegration;
using UnityEngine;

public class DialogueInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string speakerName = "Habitante";
    [SerializeField] private InkFile story;
    public bool CanInteract(BaseCharacter character) =>
        story != null && story.isCompiled && GameManager.Instance != null &&
        GameManager.Instance.currentState == GameState.Exploration;
    public string GetPrompt() => "Hablar";
    public void Interact(BaseCharacter character)
    {
        if (CanInteract(character)) DialogueRunner.Open(story, speakerName);
    }
}
