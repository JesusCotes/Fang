using Ink.UnityIntegration;
using UnityEngine;

// Se coloca en el personaje del mapa. El seguidor usa un prefab independiente.
public class RecruitableCharacter : MonoBehaviour, IInteractable
{
    [SerializeField] private BaseCharacter companionPrefab;
    [SerializeField] private string displayName = "Aliado";
    [Tooltip("Opcional. Sin historia se muestra una confirmación de reclutamiento.")]
    [SerializeField] private InkFile story;
    [Tooltip("Retrato opcional para la conversación.")]
    [SerializeField] private Sprite portrait;
    [Tooltip("Bandera opcional necesaria para unirse al grupo.")]
    [SerializeField] private string requiredFlag;

    public string DisplayName => displayName;
    public Sprite Portrait
    {
        get
        {
            if (portrait != null) return portrait;
            var sprite = GetComponentInChildren<SpriteRenderer>();
            return sprite != null ? sprite.sprite : null;
        }
    }
    public bool HasJoined => PartyRoster.Contains(companionPrefab);

    private void OnEnable()
    {
        if (!Application.isPlaying) return;
        PartyRoster.Changed += RefreshPresence;
        RefreshPresence();
    }

    private void OnDisable() => PartyRoster.Changed -= RefreshPresence;

    private void RefreshPresence()
    {
        if (HasJoined) gameObject.SetActive(false);
    }

    public bool CanInteract(BaseCharacter character) => character != null &&
        character == BaseCharacter.PlayerInstance && companionPrefab != null && !HasJoined &&
        GameManager.Instance != null && GameManager.Instance.currentState == GameState.Exploration;

    public string GetPrompt() => "Hablar con " + displayName;

    public void Interact(BaseCharacter character)
    {
        if (!CanInteract(character)) return;
        if (story != null) DialogueRunner.Open(story, displayName, this);
        else DialogueRunner.OpenRecruitment(this);
    }

    public string RecruitmentIssue()
    {
        if (companionPrefab == null || companionPrefab.gameObject.scene.IsValid() ||
            companionPrefab.characterData == null || companionPrefab.characterData.characterType != CharacterType.NPC ||
            companionPrefab.characterData.initialNPCRole != NPCRole.Ally)
            return "El aliado no está configurado.";
        if (HasJoined) return "Este aliado ya está en el grupo.";
        if (PartyRoster.IsFull) return "El grupo está lleno.";
        if (!string.IsNullOrWhiteSpace(requiredFlag) && !NarrativeProgress.HasFlag(requiredFlag))
            return "Aún no cumple las condiciones para unirse.";
        if (SaveCatalog.Instance == null || SaveCatalog.Instance.Id(companionPrefab.gameObject) == null)
            return "El aliado no está registrado en el catálogo de guardado.";
        return null;
    }

    public bool Recruit()
    {
        if (SaveService.IsLoading || GameManager.Instance == null ||
            (SceneManagement.Instance != null && SceneManagement.Instance.IsTransitioning) ||
            (GameManager.Instance.currentState != GameState.Dialogue && GameManager.Instance.currentState != GameState.Exploration))
            return false;
        string issue = RecruitmentIssue();
        if (issue != null) { JournalNotice.Show(issue); return false; }
        if (!PartyRoster.Recruit(companionPrefab)) return false;
        JournalNotice.Show(displayName + " se unió al grupo.");
        gameObject.SetActive(false);
        return true;
    }
}
