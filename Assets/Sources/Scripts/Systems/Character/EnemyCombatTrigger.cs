using UnityEngine;

// Detecta cuándo el jugador entra/sale del rango de un NPC Enemy: activa la persecución
// de NPCMovementAI y dispara el inicio de combate en GameManager.
public class EnemyCombatTrigger : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float encounterRadius = 1.5f;
    private BaseCharacter baseCharacter;
    private NPCMovementAI npcMovementAI;

    private void Awake()
    {
        baseCharacter = GetComponent<BaseCharacter>();
        npcMovementAI = GetComponent<NPCMovementAI>();
    }

    private void Start() => RefreshEncounterRange();

    public void RefreshEncounterRange()
    {
        if (baseCharacter == null || baseCharacter.characterData == null ||
            baseCharacter.characterData.characterType != CharacterType.NPC ||
            baseCharacter.currentRole != NPCRole.Enemy) return;

        // Algunos prefabs tienen el círculo de detección desactivado o con radio cero.
        CircleCollider2D trigger = null, body = null;
        foreach (CircleCollider2D circle in GetComponents<CircleCollider2D>())
        {
            if (circle.isTrigger) trigger = circle;
            else body = circle;
        }
        if (trigger == null)
        {
            trigger = gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0f;
        }
        if (trigger.enabled && trigger.radius > 0.001f) return;
        trigger.radius = encounterRadius;
        if (body != null) trigger.offset = body.offset;
        trigger.enabled = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (baseCharacter == null || baseCharacter.characterData == null ||
            baseCharacter.characterState != CharacterState.Exploration) return;
        // Solo los NPCs de tipo Enemigo reaccionan a la colisión con el jugador
        if (baseCharacter.characterData.characterType == CharacterType.NPC && baseCharacter.currentRole == NPCRole.Enemy && collision.CompareTag("Player"))
        {
            npcMovementAI.SetPlayerNear(true);
            if (GameManager.Instance != null) GameManager.Instance.EnterBattle(baseCharacter); // Dispara el inicio de combate
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (baseCharacter.characterData.characterType == CharacterType.NPC && baseCharacter.currentRole == NPCRole.Enemy && collision.CompareTag("Player"))
        {
            npcMovementAI.SetPlayerNear(false); // El enemigo deja de perseguir y vuelve a patrullar
        }
    }
}
