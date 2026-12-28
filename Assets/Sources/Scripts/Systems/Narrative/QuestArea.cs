using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class QuestArea : MonoBehaviour
{
    [SerializeField] private string areaId;
    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null || other.GetComponentInParent<BaseCharacter>() != player ||
            player.characterState != CharacterState.Exploration ||
            GameManager.Instance == null || GameManager.Instance.currentState != GameState.Exploration) return;
        QuestJournal.ReportEvent(QuestObjectiveType.Reach, areaId, areaId);
    }
}
