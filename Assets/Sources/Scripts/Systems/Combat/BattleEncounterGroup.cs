using System.Collections.Generic;
using UnityEngine;

// Coloca este componente en el padre de los NPC que deben combatir juntos.
public class BattleEncounterGroup : MonoBehaviour
{
    [Header("Incorporación por proximidad")]
    [Tooltip("Al iniciar este encuentro, buscar enemigos cercanos sin grupo o grupos que acepten incorporarse.")]
    public bool recruitNearbyEnemies;
    [Tooltip("Permite que otro encuentro incorpore a este grupo completo.")]
    public bool allowNearbyJoin;
    [Min(0)] public float recruitmentRadius = 5f;
    [Min(0)] public int maxAdditionalEnemies = 2;

    [System.Serializable]
    public class FormationSlot
    {
        public BaseCharacter character;
        public Transform position;
    }

    [Header("Formación opcional")]
    [Tooltip("Destino del jugador. Vacío conserva la selección automática.")]
    public Transform playerPosition;
    public FormationSlot[] enemyPositions;

    public BaseCharacter[] Members() => GetComponentsInChildren<BaseCharacter>(true);

    public Transform PositionFor(BaseCharacter character)
    {
        if (enemyPositions == null) return null;
        foreach (var slot in enemyPositions)
            if (slot != null && slot.character == character) return slot.position;
        return null;
    }

    public void RecruitNearby(BaseCharacter initiator, List<BaseCharacter> members, LayerMask obstacles)
    {
        if (!recruitNearbyEnemies || recruitmentRadius <= 0 || maxAdditionalEnemies <= 0) return;
        var candidates = new List<BaseCharacter>(FindObjectsByType<BaseCharacter>(FindObjectsSortMode.None));
        candidates.Sort((a, b) => {
            int distance = Vector2.Distance(a.transform.position, initiator.transform.position)
                .CompareTo(Vector2.Distance(b.transform.position, initiator.transform.position));
            return distance != 0 ? distance : a.GetInstanceID().CompareTo(b.GetInstanceID());
        });
        int added = 0;
        foreach (var candidate in candidates)
        {
            if (members.Contains(candidate) || !Eligible(candidate, initiator) ||
                Vector2.Distance(candidate.transform.position, initiator.transform.position) > recruitmentRadius) continue;
            var group = candidate.GetComponentInParent<BattleEncounterGroup>();
            if (group == this || (group != null && !group.allowNearbyJoin)) continue;
            var batch = new List<BaseCharacter>();
            foreach (var member in group != null ? group.Members() : new[] { candidate })
            {
                if (group != null && member != null && member.GetComponentInParent<BattleEncounterGroup>() != group) continue;
                if (member == null || !member.isActiveAndEnabled || member.currentRole != NPCRole.Enemy) continue;
                if (members.Contains(member) || !Eligible(member, initiator) ||
                    Vector2.Distance(member.transform.position, initiator.transform.position) > recruitmentRadius ||
                    !ClearSight(initiator, member, obstacles)) { batch.Clear(); break; }
                batch.Add(member);
            }
            // Los grupos definidos entran completos o permanecen separados.
            if (batch.Count == 0 || added + batch.Count > maxAdditionalEnemies) continue;
            members.AddRange(batch);
            added += batch.Count;
        }
    }

    private static bool Eligible(BaseCharacter candidate, BaseCharacter initiator) =>
        candidate != null && candidate != initiator && candidate.isActiveAndEnabled &&
        candidate.gameObject.scene == initiator.gameObject.scene && candidate.characterData != null &&
        candidate.currentRole == NPCRole.Enemy && candidate.currentHealth > 0 &&
        candidate.characterState == CharacterState.Exploration;

    private static bool ClearSight(BaseCharacter a, BaseCharacter b, LayerMask obstacles)
    {
        foreach (var hit in Physics2D.LinecastAll(a.transform.position, b.transform.position, obstacles))
            if (!hit.collider.isTrigger && !hit.transform.IsChildOf(a.transform) && !hit.transform.IsChildOf(b.transform)) return false;
        return true;
    }
}
