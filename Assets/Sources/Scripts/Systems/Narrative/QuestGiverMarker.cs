using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class QuestGiverMarker : MonoBehaviour
{
    [SerializeField] private string questId;
    private SpriteRenderer marker;
    private Vector3 origin;

    private void Awake()
    {
        marker = GetComponent<SpriteRenderer>();
        origin = transform.localPosition;
    }

    private void Update()
    {
        var state = NarrativeProgress.GetQuest(questId);
        marker.enabled = state != NarrativeProgress.QuestStatus.Completed;
        marker.color = state == NarrativeProgress.QuestStatus.Active ? new Color(.75f, 1f, 1f) : Color.white;
        transform.localPosition = origin + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * .045f);
    }
}
