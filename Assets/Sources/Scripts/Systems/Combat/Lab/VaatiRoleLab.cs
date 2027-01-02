using UnityEngine;

// Configura el encuentro antes de que se registren el jugador y el grupo.
[DefaultExecutionOrder(-9000)]
public sealed class VaatiRoleLab : MonoBehaviour
{
    public enum Role { Enemy, Player, Ally }
    [Tooltip("Elegir antes de entrar en Play. Player y Ally se enfrentan al Blue Imp.")]
    public Role role;
    public enum Form { Sorcerer, Reborn }
    [SerializeField, Tooltip("Forma al entrar en combate. Durante la exploración siempre es Sorcerer.")]
    private Form startingForm;
    [SerializeField] private BaseCharacter link, blueImp, vaatiEnemy, vaatiPlayer, allyPrefab;
    [SerializeField, Tooltip("Inicia el encuentro sin esperar a que el jugador se acerque.")]
    private bool startBattle;
    public BaseCharacter Opponent => role == Role.Enemy ? vaatiEnemy : blueImp;

    private void Awake()
    {
        if (role != Role.Ally)
            ConfigureForm(role == Role.Player ? vaatiPlayer : vaatiEnemy);
        link.gameObject.SetActive(role != Role.Player);
        vaatiPlayer.gameObject.SetActive(role == Role.Player);
        blueImp.gameObject.SetActive(role != Role.Enemy);
        vaatiEnemy.gameObject.SetActive(role == Role.Enemy);
    }

    private BattleForm labForm;

    private void OnDestroy()
    {
        if (labForm) labForm.StartTransformed = false;
    }

    private void ConfigureForm(BaseCharacter actor)
    {
        if (actor && actor.TryGetComponent(out labForm))
            labForm.StartTransformed = startingForm == Form.Reborn;
    }

    private bool ConfigureCompanion()
    {
        var world = PartyWorld.Current;
        if (!world) return false;
        foreach (var member in PartyRoster.Members)
        {
            if (member.Prefab != allyPrefab || !world.TryGetCharacter(member, out var actor)) continue;
            ConfigureForm(actor);
            return true;
        }
        return false;
    }

    private System.Collections.IEnumerator Start()
    {
        if (role == Role.Ally && !PartyRoster.Recruit(allyPrefab))
            Debug.LogError("No se pudo incorporar a Vaati al grupo.", this);
        if (role == Role.Ally && PartyRoster.Contains(allyPrefab))
            yield return new WaitUntil(ConfigureCompanion);
        if (!startBattle) yield break;
        yield return new WaitForSeconds(1.5f);
        if (Opponent.characterState == CharacterState.Exploration)
            GameManager.Instance.EnterBattle(Opponent);
    }
}
