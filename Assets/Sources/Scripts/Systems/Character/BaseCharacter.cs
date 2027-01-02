using UnityEngine;
using UnityEngine.AI;

// Orquestador universal para todo character (Player y NPC): mismos componentes en todos los prefabs,
// solo varían characterData, sprites y Animator Controller. Centraliza identidad, salud, estado de
// combate y decide qué otro componente (Player/NPC) está activo según SetCharacterType.
[RequireComponent(typeof(Rigidbody2D), typeof(NavMeshAgent))]
[RequireComponent(typeof(CharacterAnimator), typeof(PlayerMovementController), typeof(NPCMovementAI))]
[RequireComponent(typeof(EnemyCombatTrigger))]
public class BaseCharacter : MonoBehaviour
{
    [Header("Base Components")]
    public Rigidbody2D rb;
    public Animator anim;
    public NavMeshAgent agent; // Solo se usa para mover NPCs; el Player se mueve por Rigidbody2D

    [Header("Base Settings")]
    public CharacterData characterData; // ScriptableObject con stats y parámetros de movimiento/IA
    public NPCRole currentRole;
    public CharacterState characterState = CharacterState.Exploration; // Exploration = mundo abierto, Battle = combate por turnos

    // Referencia global al jugador activo, accesible desde cualquier NPC (ej. para perseguirlo)
    public static BaseCharacter PlayerInstance { get; protected set; }
    public CharacterType CurrentType { get; private set; }
    public float currentHealth;
    public float currentMana;
    public BattleInventory BattleInventory { get; private set; }

    private CharacterAnimator characterAnimator;
    private PartyFollower partyFollower;
    private PlayerMovementController playerMovement;
    private NPCMovementAI npcMovementAI;
    private bool initializedForBattle;

    protected virtual void Awake()
    {
        SaveService.TraceSceneStep("BaseCharacter.Awake begin " + name);
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (anim == null) anim = GetComponent<Animator>();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        characterAnimator = GetComponent<CharacterAnimator>();
        playerMovement = GetComponent<PlayerMovementController>();
        npcMovementAI = GetComponent<NPCMovementAI>();

        if (agent != null)
        {
            // Se desactivan porque el juego es 2D top-down: la rotación/eje Y del agent no aplican
            agent.updateRotation = false;
            agent.updateUpAxis = false;
        }
        SaveService.TraceSceneStep("BaseCharacter.Awake end " + name);
    }

    protected virtual void Start()
    {
        SaveService.TraceSceneStep("BaseCharacter.Start begin " + name);
        if (initializedForBattle) return;
        if (characterData != null && characterData.characterType == CharacterType.Player &&
            PlayerInstance != null && PlayerInstance != this)
        {
            Destroy(gameObject);
            return;
        }
        if (characterData != null) InitCharacter();
        SaveService.TraceSceneStep("BaseCharacter.Start end " + name);
    }

    // Inicializa una sola vez al compañero que acompañará al jugador.
    public void InitializePartyCompanion(float health, float mana)
    {
        initializedForBattle = true;
        characterState = CharacterState.Battle;
        InitCharacter();
        currentHealth = Mathf.Clamp(health, 0, characterData.maxHealth);
        currentMana = Mathf.Clamp(mana, 0, characterData.maxMana);
        if (npcMovementAI != null) npcMovementAI.StopAI();
        characterState = CharacterState.Exploration;
    }

    // Compatibilidad con compañeros creados directamente para un combate.
    public void InitializeBattleCompanion(float health, float mana)
    {
        InitializePartyCompanion(health, mana);
        characterState = CharacterState.Battle;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
    }

    protected virtual void OnEnable() => CharacterBodyCollisions.Register(this);

    protected virtual void OnDisable() => CharacterBodyCollisions.Unregister(this);
    protected virtual void OnDestroy()
    {
        if (PlayerInstance == this) PlayerInstance = null;
    }

    // Punto de entrada para inicializar el personaje a partir de su CharacterData
    public void InitCharacter()
    {
        currentRole = characterData.initialNPCRole;
        currentHealth = characterData.maxHealth;
        currentMana = characterData.maxMana;
        BattleInventory = new BattleInventory(characterData.startingItems);
        SetCharacterType(characterData.characterType); // Decide si se configura como Player o NPC
        GetComponent<EnemyCombatTrigger>()?.RefreshEncounterRange();
    }

    // Cambia el comportamiento del personaje entre Player (input manual) y NPC (IA por NavMeshAgent)
    public void SetCharacterType(CharacterType newType)
    {
        CurrentType = newType;

        if (CurrentType == CharacterType.Player)
        {
            PlayerInstance = this;
            // Conserva salud, maná e inventario durante las transiciones de mapa.
            transform.SetParent(null, true);
            DontDestroyOnLoad(gameObject);
            if (agent != null) agent.enabled = false; // El Player no usa pathfinding, se mueve por input
            npcMovementAI.StopAI();
            playerMovement.enabled = true;
            gameObject.tag = "Player";

            // Desmarcar Freeze Position en X y Y para el jugador
            if (rb != null)
            {
                rb.constraints &= ~(RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY);
            }

            // Notificamos a la cámara que hay un nuevo objetivo
            if (CameraController.Instance != null) CameraController.Instance.SetPlayerCameraFollow();
        }
        else
        {
            if (PlayerInstance == this) PlayerInstance = null;
            if (agent != null) agent.enabled = true;
            gameObject.tag = "Untagged"; // O el tag que uses para NPCs
            playerMovement.enabled = false;
            npcMovementAI.StartAI(); // Arranca la IA de patrulla/persecución

            // Marcar Freeze Position en X y Y para el NPC (el Rigidbody2D no debe moverlo, lo mueve el agent)
            if (rb != null)
            {
                rb.constraints |= (RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY);
            }
        }
    }

    protected virtual void Update()
    {
        if (characterData == null) return;

        // Lógica específica para cuando el personaje sabe que está en combate
        if (characterState == CharacterState.Battle)
        {
            // BattleManager controla movimiento y animación durante el encuentro.
            return;
        }

        // Lógica de Exploración (Solo si no está en combate)
        if (CurrentType == CharacterType.Player)
            playerMovement.Tick(); // Input del teclado -> velocidad del Rigidbody2D
        else if (partyFollower != null && partyFollower.IsReplaying)
            characterAnimator.UpdateLocomotion(partyFollower.ReplayVelocity,
                partyFollower.ReplayVelocity.magnitude > (characterData.walkSpeed + characterData.runSpeed) * .5f);
        else if (partyFollower != null && partyFollower.IsWaitingForBox)
            characterAnimator.UpdateAnimations(partyFollower.BoxMotionVelocity);
        else if (agent.isActiveAndEnabled)
            characterAnimator.UpdateLocomotion(agent.velocity, agent.speed > characterData.walkSpeed); // NPC: la animación sigue la velocidad calculada por el NavMeshAgent
        else
            characterAnimator.UpdateAnimations(Vector2.zero);
    }

    public void RegisterPartyFollower(PartyFollower follower) => partyFollower = follower;

    public void SetNPCRole(NPCRole newRole)
    {
        currentRole = newRole;
        GetComponent<EnemyCombatTrigger>()?.RefreshEncounterRange();
        Debug.Log($"{characterData.characterName} ahora es {newRole}");
    }

    // Passthrough para que otros sistemas (ej. BattleManager) animen sin conocer CharacterAnimator directamente
    public void UpdateAnimations(Vector2 velocity = default) => characterAnimator.UpdateAnimations(velocity);

    public void FaceBattleTarget(Vector2 direction) => characterAnimator.FaceBattleDirection(direction);
    public void SetBattlePose(BattleParticipant actor, bool suppressPose = false) =>
        characterAnimator?.SetBattlePose(actor, suppressPose);

    // Métodos sin argumentos disponibles para eventos de exploración.
    public void PlayAttackAnimation() => PlayActionAnimation(false, Vector2.zero);
    public void PlayCastAnimation() => PlayActionAnimation(true, Vector2.zero);

    public bool PlayActionAnimation(bool casting, Vector2 direction, float duration = 0f) =>
        characterAnimator != null && characterAnimator.PlayAction(casting, direction, duration);

    public void StopActionAnimation() => characterAnimator?.StopAction();

    public bool PlayJumpAnimation(Vector2 direction, float duration) =>
        characterAnimator != null && characterAnimator.PlayJump(direction, duration);

    public void UpdateJumpFacing(Vector2 direction) => characterAnimator?.UpdateJumpFacing(direction);

    public bool PlayDefeatAnimation() => characterAnimator != null && characterAnimator.PlayDefeat();
    public bool IsDefeatAnimationActive => characterAnimator != null && characterAnimator.DefeatActive;
    public void ResetDefeatAnimation() => characterAnimator?.ResetDefeat();
}
