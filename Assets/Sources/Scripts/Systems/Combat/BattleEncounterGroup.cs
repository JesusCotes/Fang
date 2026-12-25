using UnityEngine;

// Coloca este componente en el padre de los NPC que deben combatir juntos.
public class BattleEncounterGroup : MonoBehaviour
{
    public BaseCharacter[] Members() => GetComponentsInChildren<BaseCharacter>(true);
}
