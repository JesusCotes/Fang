using System.Collections.Generic;
using UnityEngine;

// Añadir a un objeto de la escena inicial para definir los compañeros iniciales.
public class PartyRosterSetup : MonoBehaviour
{
    [SerializeField] private List<BaseCharacter> startingCompanions = new List<BaseCharacter>();

    private void Start()
    {
        foreach (var prefab in startingCompanions) PartyRoster.Recruit(prefab);
    }
}
