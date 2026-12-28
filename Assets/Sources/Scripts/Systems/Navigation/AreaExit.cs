using UnityEngine;

public class AreaExit : MonoBehaviour
{
    [SerializeField] private string sceneToLoad;
    [SerializeField] private string sceneTransitionName;
    [Header("Acceso opcional")]
    [Tooltip("Indicador narrativo necesario para cruzar esta salida.")]
    [SerializeField] private string requiredFlag;
    [SerializeField] private string requiredQuestId;
    [Min(0), SerializeField] private int requiredQuestStage;
    [SerializeField] private string lockedMessage = "El paso está cerrado.";

    private bool AccessAllowed() =>
        (string.IsNullOrWhiteSpace(requiredFlag) || NarrativeProgress.HasFlag(requiredFlag)) &&
        (string.IsNullOrWhiteSpace(requiredQuestId) ||
         (NarrativeProgress.GetQuest(requiredQuestId) != NarrativeProgress.QuestStatus.Inactive &&
          QuestJournal.Stage(requiredQuestId) >= requiredQuestStage));

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryTransition(other, true);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        // Permite cruzar si el acceso se abre mientras el jugador está en el área.
        TryTransition(other, false);
    }

    private void TryTransition(Collider2D other, bool notify)
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null || other.GetComponentInParent<BaseCharacter>() != player ||
            player.characterState != CharacterState.Exploration) return;
        if (GameManager.Instance != null && GameManager.Instance.currentState == GameState.Battle) return;
        if (SceneManagement.Instance == null || SceneManagement.Instance.IsTransitioning ||
            GameManager.Instance == null || GameManager.Instance.currentState != GameState.Exploration) return;
        if (!AccessAllowed())
        {
            if (notify)
            {
                string missing = string.IsNullOrWhiteSpace(requiredQuestId) ? null :
                    QuestJournal.MissingObjective(requiredQuestId, requiredQuestStage);
                JournalNotice.Show(missing ?? lockedMessage);
            }
            return;
        }
        if (SceneManagement.Instance != null)
            SceneManagement.Instance.BeginTransition(sceneToLoad, sceneTransitionName);
    }
}
