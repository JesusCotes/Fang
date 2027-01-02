using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum BattleState { Start, PlayerTurn, EnemyTurn, Busy, Won, Lost, Charging }

public class BattleManager : Singleton<BattleManager>
{
    public BattleState state;
    public List<BaseCharacter> playerParty = new List<BaseCharacter>();
    public List<BaseCharacter> enemyParty = new List<BaseCharacter>();
    [HideInInspector] public LayerMask obstacleLayer;
    [HideInInspector] public float characterRadius = 0.3f;
    [HideInInspector, SerializeField] private float battleSpacing = 3f;
    [SerializeField] private string positioningResult;
    [Header("Aguante")]
    [Tooltip("Activa la ruptura de aguante para el jugador y sus aliados. Cada personaje conserva su ajuste individual.")]
    [HideInInspector, SerializeField] private bool enablePartyStamina;
    [Header("Interfaz de combate")]
    [HideInInspector, SerializeField] private bool showEnemyCombatantUI;
    [HideInInspector, SerializeField] private bool showEnemyStamina = true;
    [Header("Impacto de combate")]
    [HideInInspector, SerializeField] private BattleImpactSettings impactSettings = new BattleImpactSettings();
    public BattleImpactSettings ImpactSettings => impactSettings;
    public bool ShowEnemyCombatantUI => showEnemyCombatantUI;
    public bool ShowEnemyInspection { get; private set; }
    public bool ShowEnemyStamina => showEnemyStamina;
    public bool ShowPartyStamina => enablePartyStamina;
    public BaseCharacter ActionVisualActor { get; private set; }
    [Header("Active Time Battle")]
    [HideInInspector, SerializeField, Min(.1f)] private float atbFillSeconds = 4f;
    [HideInInspector, SerializeField, Min(1f)] private float atbReferenceSpeed = 3f;
    [Tooltip("Pausa el reloj al abrir habilidades, objetos o selección de objetivo.")]
    [HideInInspector, SerializeField] private bool waitWhileSelecting;
    [Header("Parry")]
    [HideInInspector, SerializeField] private bool enableParry = true;
    [HideInInspector, SerializeField, Min(.25f)] private float parryWindupSeconds = .65f;
    [HideInInspector, SerializeField, Min(.05f)] private float parryWindowSeconds = .2f;
    private BattleParryVisualSettings parryVisual = new BattleParryVisualSettings();
    private bool parryActive, parryOpen, parryAttempted, parrySucceeded;
    [Header("Ataques temporizados")]
    [HideInInspector, SerializeField] private bool enableTimedBasicHits = true;
    [HideInInspector, SerializeField, Min(.05f)] private float timedHitWindowSeconds = .18f;
    [Header("Combo compartido")]
    [HideInInspector, SerializeField, Min(1)] private int comboCapacity = 5;
    [HideInInspector, SerializeField, Min(0)] private int initialComboPoints;
    [HideInInspector, SerializeField, Min(0)] private int basicComboGain = 1;
    [HideInInspector, SerializeField, Min(0)] private int abilityComboGain = 1;
    [HideInInspector, SerializeField, Min(0)] private int parryComboGain = 1;
    [HideInInspector, SerializeField, Min(0)] private int doubleHitComboBonus = 1;
    private readonly BattleComboMeter comboMeter = new BattleComboMeter();
    public int ComboPoints => comboMeter.Points;
    public int ComboCapacity => comboMeter.Capacity;
    [Header("Contraposición elemental")]
    [HideInInspector, SerializeField] private BattleElementSettings elementSettings = new BattleElementSettings();
    [HideInInspector, SerializeField] private BattleTerrainSettings terrainSettings = new BattleTerrainSettings();
    private readonly BattleTerrainSystem terrain = new BattleTerrainSystem();
    private readonly List<BattleParticipant> terrainActors = new List<BattleParticipant>();
    private bool timedHitActive, timedHitOpen, timedHitAttempted, timedHitSucceeded;

    private readonly BattleTurnSequence sequence = new BattleTurnSequence();
    private readonly Dictionary<BaseCharacter, BattleForm> battleForms = new();

    private void RestoreForms()
    {
        foreach (var form in battleForms.Values)
            if (form) form.Revert();
        battleForms.Clear();
    }

    private readonly BattleTimeGauge timeGauge = new BattleTimeGauge();
    private readonly List<BattleIdleVariation> idleVariations = new List<BattleIdleVariation>();
    private readonly List<EnemyDeathVisual> deaths = new List<EnemyDeathVisual>();
    private readonly List<EnemyDeathVisual> finishingDeaths = new List<EnemyDeathVisual>();
    private readonly Dictionary<BaseCharacter, float> enemySpeeds = new Dictionary<BaseCharacter, float>();
    private sealed class PositionMove
    {
        public BaseCharacter Character;
        public NavMeshAgent Agent;
        public Vector3 Destination;
        public List<Vector2> Waypoints;
        public int WaypointIndex;
        public float OriginalSpeed, OriginalStoppingDistance, Timeout, Elapsed, Stalled;
        public Vector2 LastPosition;
        public int RecoveryAttempts;
    }
    private readonly List<PositionMove> activePositionMoves = new List<PositionMove>();
    private bool groupPositioningValid;
    private string groupPositioningFailure;
    private readonly Dictionary<BaseCharacter, Vector2> entryVitals = new Dictionary<BaseCharacter, Vector2>();
    private readonly Dictionary<BattleParticipant, BaseCharacter> actors = new Dictionary<BattleParticipant, BaseCharacter>();
    private readonly List<BaseCharacter> targets = new List<BaseCharacter>();
    private readonly List<BattleEnvironmentObject> environmentTargets = new List<BattleEnvironmentObject>();
    private readonly Dictionary<BaseCharacter, PartyRoster.Member> companions = new Dictionary<BaseCharacter, PartyRoster.Member>();
    private BattleParticipant commandActor;
    private BaseCharacter CommandCharacter => commandActor != null && actors.TryGetValue(commandActor, out var c) ? c : player;
    private Dictionary<BattleItem, int> entryItems;
    private BaseCharacter player, enemy;
    private PlayerMovementController movement;
    private WorldBattleHud hud;
    private WorldBattleMotion motion;
    private Coroutine routine;
    private bool selectingTarget;
    private bool cameraRestorePending;
    private int targetIndex;
    private int pointerArmedIndex = -1;
    private int targetCycleDirection;
    private int targetOpenedFrame;
    private BattleAbility selectedAbility;
    private BattleItem selectedItem;
    private int comboAvailability;
    private readonly List<BattleEnvironmentObject> environmentObjects = new List<BattleEnvironmentObject>();
    private readonly HashSet<BattleEnvironmentObject> usedEnvironment = new HashSet<BattleEnvironmentObject>();
    private WorldBattleHud.Page menuPage = WorldBattleHud.Page.Actions;
    public BattleTimeGauge TimeGauge => timeGauge;
    public BaseCharacter CharacterFor(BattleParticipant participant) =>
        participant != null && actors.TryGetValue(participant, out var character) ? character : null;

    [SerializeField] private BattleVisualPriorities visualPriorities = new BattleVisualPriorities();
    private BattleAbilityEffects abilityEffects;

    protected override void Awake()
    {
        base.Awake();
        abilityEffects = new BattleAbilityEffects(transform, visualPriorities);
        ApplyGlobalRules();
    }

    private void ApplyGlobalRules()
    {
        var rules = Resources.Load<BattleRules>(BattleRules.ResourcePath);
        if (rules == null)
        {
            Debug.LogError("Falta Resources/Combat/BattleRules. Se conservarán los valores locales.", this);
            return;
        }
        obstacleLayer = rules.obstacleLayer;
        characterRadius = rules.characterRadius;
        battleSpacing = rules.battleSpacing;
        enablePartyStamina = rules.enablePartyStamina;
        showEnemyCombatantUI = rules.showEnemyCombatantUI;
        ShowEnemyInspection = rules.showEnemyInspection;
        showEnemyStamina = rules.showEnemyStamina;
        impactSettings = rules.impactSettings ?? new BattleImpactSettings();
        atbFillSeconds = rules.atbFillSeconds;
        atbReferenceSpeed = rules.atbReferenceSpeed;
        waitWhileSelecting = rules.waitWhileSelecting;
        enableParry = rules.enableParry;
        parryWindupSeconds = rules.parryWindupSeconds;
        parryWindowSeconds = rules.parryWindowSeconds;
        parryVisual = rules.parryVisual ?? new BattleParryVisualSettings();
        enableTimedBasicHits = rules.enableTimedBasicHits;
        timedHitWindowSeconds = rules.timedHitWindowSeconds;
        comboCapacity = rules.comboCapacity;
        initialComboPoints = rules.initialComboPoints;
        basicComboGain = rules.basicComboGain;
        abilityComboGain = rules.abilityComboGain;
        parryComboGain = rules.parryComboGain;
        doubleHitComboBonus = rules.doubleHitComboBonus;
        elementSettings = rules.elementSettings ?? new BattleElementSettings();
        terrainSettings = rules.terrainSettings ?? new BattleTerrainSettings();
    }

    private void OnEnable()
    {
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private void OnDisable()
    {
        RestoreForms();
        abilityEffects?.Clear();
        ClearDeaths(false);
        foreach (var death in finishingDeaths) death.Release(true);
        finishingDeaths.Clear();
        ClearBattlePoses();
        terrain.End();
        ActionVisualActor = null;
        parryActive = parryOpen = false;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        cameraRestorePending = false;
        if (motion != null) motion.StopPresentation();
    }

    public bool CanStartBattle(BaseCharacter worldEnemy)
    {
        var p = BaseCharacter.PlayerInstance;
        return player == null && p != null && worldEnemy != null && p != worldEnemy &&
            p.characterData != null && worldEnemy.characterData != null &&
            p.characterState == CharacterState.Exploration && worldEnemy.characterState == CharacterState.Exploration &&
            p.currentHealth > 0 && worldEnemy.currentHealth > 0;
    }

    public void SetupBattle(BaseCharacter worldEnemy)
    {
        if (!CanStartBattle(worldEnemy)) return;
        ApplyGlobalRules();
        player = BaseCharacter.PlayerInstance;
        enemy = worldEnemy;
        movement = player.GetComponent<PlayerMovementController>();
        playerParty.Clear();
        enemyParty.Clear();
        companions.Clear();
        commandActor = null;
        enemySpeeds.Clear();
        entryVitals.Clear();
        environmentObjects.Clear();
        usedEnvironment.Clear();
        Vector2 encounterCenter = ((Vector2)player.transform.position + (Vector2)enemy.transform.position) * .5f;
        foreach (var element in FindObjectsByType<BattleEnvironmentObject>(FindObjectsSortMode.None))
            if (element.gameObject.scene == enemy.gameObject.scene && element.IsInRange(encounterCenter))
                environmentObjects.Add(element);
        environmentObjects.Sort((a, b) => string.CompareOrdinal(a.displayName, b.displayName));
        terrain.Begin(environmentObjects, terrainSettings);
        playerParty.Add(player);
        enemyParty.Add(enemy);
        var group = enemy.GetComponentInParent<BattleEncounterGroup>();
        if (group != null)
            foreach (var member in group.Members())
                if (member != null && member != enemy && member != player && member.isActiveAndEnabled &&
                    member.GetComponentInParent<BattleEncounterGroup>() == group &&
                    member.gameObject.scene == enemy.gameObject.scene && member.characterData != null &&
                    member.currentRole == NPCRole.Enemy && member.currentHealth > 0 &&
                    member.characterState == CharacterState.Exploration)
                    enemyParty.Add(member);
        if (group != null)
            group.RecruitNearby(enemy, enemyParty, obstacleLayer | player.characterData.obstacleLayer | enemy.characterData.obstacleLayer);
        if (PartyRoster.Members.Count > 0)
        {
            var world = PartyWorld.Ensure();
            world.EnsureMembers(enemyParty, obstacleLayer | enemy.characterData.obstacleLayer);
            foreach (var member in PartyRoster.Members)
            {
                if (!world.TryGetCharacter(member, out var character)) continue;
                companions.Add(character, member);
                playerParty.Add(character);
                character.GetComponent<PartyFollower>()?.StopFollowing();
                character.UpdateAnimations(Vector2.zero);
                character.characterState = CharacterState.Battle;
                SaveVitals(character);
            }
        }
        SaveVitals(player);
        entryItems = player.BattleInventory?.Snapshot();
        movement?.StopForBattle();
        foreach (var member in enemyParty)
        {
            SaveVitals(member);
            enemySpeeds[member] = member.agent != null ? member.agent.speed : 0f;
            var ai = member.GetComponent<NPCMovementAI>();
            ai?.StopAI();
            ai?.SetPlayerNear(false);
            if (member.agent != null && member.agent.isActiveAndEnabled && member.agent.isOnNavMesh)
            {
                member.agent.ResetPath();
                member.agent.isStopped = true;
            }
            member.UpdateAnimations(Vector2.zero);
            member.characterState = CharacterState.Battle;
        }
        player.characterState = CharacterState.Battle;
        state = BattleState.Start;
        hud = WorldBattleHud.Create(this);
        Show(WorldBattleHud.Page.Positioning, "Preparando combate");
        CameraController.Instance?.SetBattleCamera(playerParty, enemyParty);
        routine = StartCoroutine(PositionThenStart());
    }

    private void SaveVitals(BaseCharacter character)
    {
        entryVitals[character] = new Vector2(character.currentHealth, character.currentMana);
    }
    private IEnumerator PositionThenStart()
    {
        float delay = 0;
        foreach (var member in entryVitals.Keys)
        {
            if (!member || !member.TryGetComponent<BattleForm>(out var form) || !form.isActiveAndEnabled) continue;
            delay = Mathf.Max(delay, form.Begin(obstacleLayer));
            if (form.Active) battleForms.Add(member, form);
        }
        if (delay > 0) yield return new WaitForSeconds(delay);
        if (!player || !enemy || !hud) { routine = null; RestoreExploration(false); yield break; }
        positioningResult = "Sin ruta válida";
        bool agentMoving = enemy.agent != null && enemy.agent.isActiveAndEnabled && enemy.agent.isOnNavMesh;
        LayerMask obstacles = obstacleLayer | player.characterData.obstacleLayer | enemy.characterData.obstacleLayer;
        var group = enemy.GetComponentInParent<BattleEncounterGroup>();
        var playerSlot = group != null ? group.playerPosition : null;
        var enemySlot = group != null ? group.PositionFor(enemy) : null;
        if (movement == null || !agentMoving)
        {
            AbortPositioning("Movimiento principal no disponible");
            yield break;
        }
        // Toda la formación se calcula antes de mover a cualquier participante.
        if (!WorldBattlePositioning.TryPlanFormation(player, enemy, playerParty, enemyParty, battleSpacing,
            obstacles, playerSlot, enemySlot, out var formation, out var reason))
        {
            AbortPositioning(reason);
            yield break;
        }
        NavMeshPath path = formation.PlayerPath;
        var primaryMove = formation.Moves[0];
        Vector3 destination = primaryMove.Destination;
        {
            float stoppingDistance = enemy.agent.stoppingDistance;
            enemy.agent.speed = enemy.characterData.walkSpeed;
            enemy.agent.stoppingDistance = 0f;
            enemy.agent.isStopped = false;
            bool accepted = enemy.agent.SetPath(primaryMove.Path);
            positioningResult = accepted ? "Tiempo agotado" : "Destino rechazado";
            Vector3[] corners = path.corners;
            int corner = 0;
            float elapsed = 0f;
            Vector2 lastPlayerPosition = player.rb.position;
            Vector2 lastEnemyPosition = enemy.transform.position;
            float stalled = 0f;
            while (accepted && elapsed < 5f)
            {
                if (player == null || enemy == null || enemy.agent == null || !enemy.agent.isActiveAndEnabled || !enemy.agent.isOnNavMesh)
                {
                    routine = null;
                    RestoreExploration(false);
                    yield break;
                }
                if (elapsed > 0.1f && !enemy.agent.pathPending && enemy.agent.hasPath &&
                    enemy.agent.pathStatus != NavMeshPathStatus.PathComplete)
                {
                    positioningResult = "Ruta interrumpida";
                    break;
                }
                while (corner < corners.Length && Vector2.Distance(player.rb.position, corners[corner]) < 0.12f) corner++;
                if (corner >= corners.Length && Vector2.Distance(enemy.transform.position, destination) < 0.25f)
                {
                    positioningResult = "Completado";
                    break;
                }
                Vector2 direction = corner < corners.Length ? (Vector2)corners[corner] - player.rb.position : Vector2.zero;
                movement.MoveForBattle(direction);
                enemy.UpdateAnimations(enemy.agent.velocity);
                Vector2 playerPosition = player.rb.position;
                Vector2 enemyPosition = enemy.transform.position;
                if (Vector2.Distance(playerPosition, lastPlayerPosition) + Vector2.Distance(enemyPosition, lastEnemyPosition) < 0.001f)
                    stalled += Time.fixedDeltaTime;
                else stalled = 0f;
                lastPlayerPosition = playerPosition;
                lastEnemyPosition = enemyPosition;
                if (stalled > 0.75f)
                {
                    positioningResult = "Movimiento bloqueado";
                    break;
                }
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            if (enemy != null && enemy.agent != null) enemy.agent.stoppingDistance = stoppingDistance;
            if (positioningResult != "Completado")
            {
                AbortPositioning("La ruta principal se interrumpió: " + positioningResult);
                yield break;
            }
        }

        if (player == null || enemy == null) { routine = null; RestoreExploration(false); yield break; }
        if (movement != null) movement.StopForBattle();
        enemy.UpdateAnimations(Vector2.zero);
        StopEnemyAgent();
        if (enemy.agent != null) enemy.agent.speed = enemySpeeds[enemy];
        FaceEachOther();
        enemyParty.RemoveAll(member => member == null);
        yield return PositionGroup(formation);
        if (player == null || enemy == null || hud == null) { routine = null; RestoreExploration(false); yield break; }
        if (groupPositioningValid)
        {
            CameraController.Instance?.SetBattleCamera(playerParty, enemyParty);
            CameraController.Instance?.SnapBattleFraming();
            yield return null;
            yield return null;
        }
        // Cinemachine puede tardar varios fotogramas en alcanzar el centro y aplicar el Confiner.
        float settleTime = 0f;
        while (groupPositioningValid && !WorldBattlePositioning.IsGroupVisible(playerParty, enemyParty) && settleTime < 1.5f)
        {
            settleTime += Time.unscaledDeltaTime;
            yield return null;
        }
        if (!groupPositioningValid || !WorldBattlePositioning.IsGroupVisible(playerParty, enemyParty))
        {
            AbortPositioning(!groupPositioningValid ? groupPositioningFailure :
                "La cámara no alcanzó el encuadre previsto. " + WorldBattlePositioning.DescribeFrame(playerParty, enemyParty));
            yield break;
        }
        CameraController.Instance?.SetBattleCamera(playerParty, enemyParty);
        routine = null;
        StartTurns();
    }

    private void AbortPositioning(string reason)
    {
        positioningResult = reason;
        Debug.LogWarning("[BattleManager] Posicionamiento interrumpido. " + reason, this);
        routine = null;
        RestoreExploration(false);
    }

    private IEnumerator PositionGroup(WorldBattlePositioning.FormationPlan formation)
    {
        groupPositioningValid = true;
        groupPositioningFailure = null;
        // La primera ruta corresponde al enemigo principal y ya se ejecutó con Link.
        for (int i = 1; i < formation.Moves.Count; i++)
        {
            var planned = formation.Moves[i];
            var member = planned.Actor;
            if (member == null || member.agent == null || !member.agent.isActiveAndEnabled || !member.agent.isOnNavMesh)
            { groupPositioningValid = false; groupPositioningFailure = "Agente no disponible durante el movimiento"; continue; }
            var agent = member.agent;
            var move = new PositionMove { Character = member, Agent = agent, Destination = planned.Destination,
                Waypoints = planned.Waypoints, WaypointIndex = 1,
                LastPosition = member.transform.position,
                OriginalSpeed = agent.speed, OriginalStoppingDistance = agent.stoppingDistance, Timeout = Mathf.Max(4f,
                    Vector2.Distance(member.transform.position, planned.Destination) / Mathf.Max(.1f, member.characterData.walkSpeed) * 2f + 2f) };
            if (move.Waypoints != null)
            {
                float length = 0f;
                for (int j = 1; j < move.Waypoints.Count; j++)
                    length += Vector2.Distance(move.Waypoints[j - 1], move.Waypoints[j]);
                move.Timeout = Mathf.Max(move.Timeout, length / Mathf.Max(.1f, member.characterData.walkSpeed) * 2f + 2f);
            }
            agent.speed = move.Character.characterData.walkSpeed;
            agent.stoppingDistance = 0f;
            agent.isStopped = false;
            bool accepted = move.Waypoints != null
                ? move.Waypoints.Count > 1 && agent.SetDestination(move.Waypoints[1])
                : agent.SetPath(planned.Path);
            if (accepted) activePositionMoves.Add(move);
            else { groupPositioningValid = false; groupPositioningFailure = "Ruta rechazada para " + member.name; StopPositionMove(move); }
        }
        while (activePositionMoves.Count > 0)
        {
            for (int i = activePositionMoves.Count - 1; i >= 0; i--)
            {
                var move = activePositionMoves[i];
                var agent = move.Agent;
                move.Elapsed += Time.fixedDeltaTime;
                bool valid = move.Character != null && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
                bool finished = !valid || move.Elapsed >= move.Timeout;
                if (valid)
                {
                    move.Character.UpdateAnimations(agent.velocity);
                    if (move.Waypoints != null && move.WaypointIndex < move.Waypoints.Count - 1 &&
                        Vector2.Distance(move.Character.transform.position, move.Waypoints[move.WaypointIndex]) < .4f)
                    {
                        move.WaypointIndex++;
                        move.Stalled = 0f;
                        move.RecoveryAttempts = 0;
                        Vector2 waypoint = move.Waypoints[move.WaypointIndex];
                        if (!agent.SetDestination(new Vector3(waypoint.x, waypoint.y, move.Character.transform.position.z))) finished = true;
                    }
                    float distance = Vector2.Distance(move.Character.transform.position, move.Destination);
                    if (distance < .35f) finished = true;
                    // Algunos agentes 2D avanzan con hasPath en false. Medimos el movimiento real.
                    Vector2 position = move.Character.transform.position;
                    if (Vector2.Distance(position, move.LastPosition) > .001f) move.Stalled = 0f;
                    else move.Stalled += Time.fixedDeltaTime;
                    move.LastPosition = position;
                    if (!finished && !agent.pathPending && move.Stalled > .8f)
                    {
                        Vector3 target = move.Destination;
                        if (move.Waypoints != null && move.WaypointIndex < move.Waypoints.Count)
                        {
                            Vector2 waypoint = move.Waypoints[move.WaypointIndex];
                            target = new Vector3(waypoint.x, waypoint.y, move.Character.transform.position.z);
                        }
                        var retryPath = new NavMeshPath();
                        bool recovered = move.RecoveryAttempts < 1 && agent.CalculatePath(target, retryPath) &&
                            retryPath.status == NavMeshPathStatus.PathComplete &&
                            PartyNavigation.Clear(move.Character, retryPath, out _);
                        if (recovered)
                        {
                            agent.isStopped = false;
                            recovered = agent.SetPath(retryPath);
                        }
                        if (recovered) { move.RecoveryAttempts++; move.Stalled = 0f; }
                        else finished = true;
                    }
                }
                if (!finished) continue;
                if (!valid || Vector2.Distance(move.Character.transform.position, move.Destination) >= .35f)
                {
                    groupPositioningValid = false;
                    groupPositioningFailure = "Ruta incompleta de " + (move.Character != null ? move.Character.name : "participante") +
                        " en punto " + move.WaypointIndex + ", destino " + move.Destination +
                        (valid ? ", posición " + move.Character.transform.position + ", punto actual " +
                        (move.Waypoints != null && move.WaypointIndex < move.Waypoints.Count
                            ? move.Waypoints[move.WaypointIndex].ToString() : move.Destination.ToString()) +
                        ", detenido " + move.Stalled.ToString("F1") + " s, ruta " + agent.pathStatus + ", tiene ruta " + agent.hasPath : "");
                }
                StopPositionMove(move);
                activePositionMoves.RemoveAt(i);
            }
            if (activePositionMoves.Count > 0) yield return new WaitForFixedUpdate();
        }
    }

    private void StopPositionMove(PositionMove move)
    {
        var agent = move.Agent;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
            agent.speed = move.OriginalSpeed;
            agent.stoppingDistance = move.OriginalStoppingDistance;
        }
        if (move.Character == null) return;
        move.Character.UpdateAnimations(Vector2.zero);
        var lookAt = IsFriendly(move.Character) ? enemy : player;
        if (lookAt != null) move.Character.FaceBattleTarget((Vector2)(lookAt.transform.position - move.Character.transform.position));
    }

    private void StopGroupPositioning()
    {
        foreach (var move in activePositionMoves) StopPositionMove(move);
        activePositionMoves.Clear();
    }


    private void StartTurns()
    {
        comboMeter.Reset(comboCapacity, initialComboPoints);
        sequence.ConfigureElements(elementSettings);
        selectingTarget = false;
        commandActor = null;
        actors.Clear();
        var allies = new List<BattleParticipant>();
        foreach (var member in playerParty)
        {
            if (member == null) continue;
            var ally = new BattleParticipant(member.characterData, member.currentHealth, member.currentMana);
            allies.Add(ally);
            actors[ally] = member;
        }
        if (allies.Count == 0) { RestoreExploration(false); return; }
        var p = allies[0];
        var opponents = new List<BattleParticipant>();
        foreach (var member in enemyParty)
        {
            var participant = new BattleParticipant(member.characterData, member.currentHealth, member.currentMana);
            opponents.Add(participant);
            actors[participant] = member;
        }
        if (!sequence.StartTimedBattle(p, allies, opponents, enablePartyStamina)) { RestoreExploration(false); return; }
        terrainActors.Clear();
        foreach (var pair in actors)
            if (battleForms.TryGetValue(pair.Value, out var form)) form.Bind(pair.Key);
        terrainActors.AddRange(sequence.Allies);
        terrainActors.AddRange(sequence.Enemies);
        timeGauge.Initialize(sequence.Allies, sequence.Enemies, atbFillSeconds, atbReferenceSpeed);
        idleVariations.Clear();
        foreach (var pair in actors)
            if (pair.Value != null && pair.Value.characterData?.battleVisuals?.enableIdleVariation == true)
                idleVariations.Add(new BattleIdleVariation(pair.Key, pair.Value));
        menuPage = WorldBattleHud.Page.Actions;
        hud?.BuildTimeGauges(timeGauge.Participants);
        PresentTurn();
    }

    private void SyncVitals()
    {
        foreach (var pair in actors)
            if (pair.Value != null)
            {
                bool revived = pair.Value.currentHealth <= 0 && !pair.Key.IsDefeated;
                pair.Value.currentHealth = pair.Key.CurrentHealth;
                pair.Value.currentMana = pair.Key.CurrentMana;
                if (revived)
                {
                    int index = deaths.FindIndex(d => d.Owner == pair.Value);
                    if (index >= 0)
                    {
                        deaths[index].Release(false);
                        deaths.RemoveAt(index);
                        pair.Value.gameObject.SetActive(true);
                    }
                    pair.Value.ResetDefeatAnimation();
                    timeGauge.ResetAfterRevive(pair.Key);
                }
                if (pair.Key.IsDefeated)
                {
                    var view = pair.Value;
                    if (battleForms.TryGetValue(view, out var form)) form.Revert();
                    bool animated = view.PlayDefeatAnimation();
                    if (!enemyParty.Contains(view) || deaths.Exists(d => d.Owner == view)) continue;
                    var profile = view.characterData.battleVisuals;
                    var fallback = view.characterData.visualFallbacks;
                    bool custom = profile && profile.enemyDeathMode != EnemyDeathMode.Default;
                    if (!custom && (animated || fallback == null || !fallback.enabled || !fallback.fadeOnDefeat)) continue;
                    var renderer = view.GetComponentInChildren<SpriteRenderer>();
                    if (renderer && renderer.sprite)
                        deaths.Add(new EnemyDeathVisual(view, renderer, custom ? profile : null));
                }
            }
    }

    private void PresentTurn()
    {
        var previousActor = commandActor;
        var previousPage = menuPage;
        bool wasPlayerTurn = state == BattleState.PlayerTurn;
        SyncVitals();
        PresentStatusTicks();
        state = sequence.State;
        bool changedGroup = false;
        foreach (var participant in sequence.Enemies)
            if (participant.IsDefeated && actors.TryGetValue(participant, out var fallen) && fallen != null && fallen.gameObject.activeSelf)
            {
                fallen.gameObject.SetActive(false);
                changedGroup = true;
            }
        if (changedGroup && CameraController.Instance != null)
            CameraController.Instance.SetBattleCamera(playerParty, enemyParty.FindAll(c => c != null && c.gameObject.activeSelf));
        if (state == BattleState.Won || state == BattleState.Lost)
        {
            selectingTarget = false;
            RestoreForms();
            Show(state == BattleState.Won ? WorldBattleHud.Page.Won : WorldBattleHud.Page.Lost,
                state == BattleState.Won ? "VICTORIA" : "DERROTA");
            return;
        }
        if (state != BattleState.Charging) return;
        if (TryEnemyTransformation()) return;
        enemy = actors[sequence.Enemy];
        // Conservar el personaje elegido si una acción enemiga interrumpe el menú.
        var readyAlly = CanChooseCommandActor(commandActor) ? commandActor : timeGauge.NextReady(sequence.IsAlly);
        if (readyAlly != null)
        {
            if (readyAlly.IsBroken)
            {
                selectingTarget = false;
                ClearEnvironmentTargets();
                commandActor = null;
                menuPage = WorldBattleHud.Page.Actions;
                if (!ActivateReady(readyAlly)) return;
                if (sequence.SkipBrokenTurn())
                {
                    EnsureMotion();
                    if (actors.TryGetValue(readyAlly, out var brokenActor) && brokenActor != null)
                        motion.ShowNotice(brokenActor, "Turno perdido");
                    PresentTurn();
                    return;
                }
            }
            if (commandActor != readyAlly) { selectingTarget = false; ClearEnvironmentTargets(); menuPage = WorldBattleHud.Page.Actions; }
            commandActor = readyAlly;
            state = BattleState.PlayerTurn;
            if (selectingTarget)
            {
                RefreshTargets();
                if (selectingTarget) { ShowTarget(); return; }
            }
            // Un pulso de estado puede llegar mientras el mismo menú sigue abierto.
            // Las estadísticas ya se sincronizaron y los botones conservan su foco.
            if (wasPlayerTurn && previousActor == commandActor && previousPage == menuPage) return;
            Show(menuPage, menuPage == WorldBattleHud.Page.Abilities ? "Elige una habilidad" :
                menuPage == WorldBattleHud.Page.Items ? "Elige un objeto" :
                commandActor.Data.characterName + " · Elige una acción");
        }
        else
        {
            commandActor = null;
            selectingTarget = false;
            ClearEnvironmentTargets();
            menuPage = WorldBattleHud.Page.Actions;
            Show(WorldBattleHud.Page.Waiting, "Cargando ATB");
        }
    }

    private void PresentStatusTicks()
    {
        foreach (var tick in sequence.StatusTicks)
        {
            if (actors.TryGetValue(tick.Target, out var affected) && affected != null)
            {
                EnsureMotion();
                motion.ShowImpact(affected, tick.Effect, tick.Amount, tick.Target.IsDefeated, Vector2.down, false, true);
                abilityEffects.Tick(tick.Target, tick.Effect);
            }
        }
        sequence.ClearStatusTicks();
    }

    private bool ActivateReady(BattleParticipant actor)
    {
        if (!timeGauge.Consume(actor)) return false;
        if (sequence.ActivateTimedActor(actor))
        {
            SyncVitals();
            PresentStatusTicks();
            return true;
        }
        PresentTurn();
        return false;
    }

    private void StartReadyEnemy(BattleParticipant participant)
    {
        var living = new List<BattleParticipant>();
        foreach (var ally in sequence.Allies) if (!ally.IsDefeated) living.Add(ally);
        if (living.Count == 0) return;
        var victim = living[Random.Range(0, living.Count)];
        if (!ActivateReady(participant)) return;
        var attacker = actors[participant];
        if (sequence.SkipBrokenTurn())
        {
            EnsureMotion();
            motion.ShowNotice(attacker, "Turno perdido");
            PresentTurn();
            return;
        }
        enemy = attacker;
        var ability = ChooseEnemyAbility(sequence.CurrentActor, victim);
        if (!sequence.BeginCommand(BattleState.EnemyTurn, ability, null, victim))
        {
            ability = null;
            if (!sequence.BeginAttack(BattleState.EnemyTurn)) return;
        }
        state = BattleState.Busy;
        Show(WorldBattleHud.Page.Waiting, $"{attacker.characterData.characterName} prepara su acción");
        routine = StartCoroutine(ResolveAction(attacker, ability && ability.target == BattleTargetMode.Self ? attacker : actors[victim], false, ability, null));
    }

    private static BattleAbility ChooseEnemyAbility(BattleParticipant actor, BattleParticipant target)
    {
        if (actor.CurrentMana <= 0 || actor.Data.abilities == null ||
            Random.value < actor.Data.basicAttackChance) return null;
        var candidates = new List<BattleAbility>();
        foreach (var ability in actor.Data.abilities)
            if (ability != null && !(ability is BattleComboAbility) && ability.manaCost <= actor.CurrentMana &&
                (ability.target == BattleTargetMode.Self ? ability.effect == BattleEffect.Guard && !actor.IsGuarding :
                 ability.effect == BattleEffect.Damage ||
                 (BattleStatusRules.IsStatus(ability.effect) && !target.HasStatus(ability.effect))))
                candidates.Add(ability);
        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }

    public BaseCharacter CommandingCharacter => commandActor != null ? CommandCharacter : null;
    public bool IsFriendly(BaseCharacter character) => character != null && playerParty.Contains(character);
    public IReadOnlyList<BattleAbility> Abilities
    {
        get
        {
            var result = new List<BattleAbility>();
            if (commandActor?.Data.abilities == null) return result;
            foreach (var ability in commandActor.Data.abilities)
                if (ability != null && (!(ability is BattleComboAbility combo) || FindComboPartner(combo) != null)) result.Add(ability);
            return result;
        }
    }
    public float PlayerMana => commandActor != null ? commandActor.CurrentMana : 0f;

    private BattleParticipant FindComboPartner(BattleComboAbility combo)
    {
        if (combo == null || combo.partner == null || commandActor == null || commandActor.Data == combo.partner) return null;
        BattleParticipant found = null;
        foreach (var ally in sequence.Allies)
        {
            if (ally == commandActor || ally.Data != combo.partner || ally.Data.abilities == null || !ally.Data.abilities.Contains(combo)) continue;
            if (IsComboPartnerReady(ally, combo)) return ally;
            if (found == null) found = ally;
        }
        return found;
    }

    private bool IsComboPartnerReady(BattleParticipant ally, BattleComboAbility combo) => ally != null &&
        !ally.IsDefeated && !ally.IsStunned && !ally.IsBroken && timeGauge.IsReady(ally) && ally.CurrentMana >= combo.partnerManaCost;

    public bool CanSelectAbility(BattleAbility ability) => ability != null && commandActor != null &&
        (ability.effect != BattleEffect.Transform || (ability.target == BattleTargetMode.Self &&
            CommandCharacter && CommandCharacter.TryGetComponent<BattleForm>(out var form) && form.CanTransform)) &&
        ability.manaCost <= PlayerMana && (!(ability is BattleComboAbility combo) ||
        comboMeter.CanSpend(combo.comboCost) && IsComboPartnerReady(FindComboPartner(combo), combo));

    public string AbilityButtonLabel(BattleAbility ability)
    {
        if (!(ability is BattleComboAbility combo)) return $"{ability.displayName} · {ability.manaCost} MP" +
            (ability.element != BattleElement.None ? $" · {BattleElementNames.Name(ability.element)}" : "");
        var partner = FindComboPartner(combo);
        string status = ComboStatus(combo, partner);
        return $"{ability.displayName} · {combo.comboCost} combo\n{combo.manaCost}+{combo.partnerManaCost} MP · {status}";
    }

    private string ComboStatus(BattleComboAbility combo, BattleParticipant partner)
    {
        return !comboMeter.CanSpend(combo.comboCost) ? "Falta combo" : PlayerMana < combo.manaCost ? "Sin MP" : partner == null ? "Sin compañero" : partner.IsDefeated ? "KO" : partner.IsStunned ? "Aturdido" :
            partner.IsBroken ? "Ruptura" : partner.CurrentMana < combo.partnerManaCost ? "Sin MP" : !timeGauge.IsReady(partner) ? "Cargando" : "Listo";
    }

    private int ComboAvailability()
    {
        int hash = 17;
        if (commandActor?.Data.abilities == null) return hash;
        foreach (var ability in commandActor.Data.abilities)
            if (ability is BattleComboAbility combo) hash = unchecked(hash * 31 + ComboStatus(combo, FindComboPartner(combo)).GetHashCode() + (CanSelectAbility(ability) ? 1 : 0));
        return hash;
    }
    public string StatusSummary(BaseCharacter character)
    {
        if (character == null) return "";
        foreach (var pair in actors)
        {
            if (pair.Value != character || pair.Key.IsDefeated) continue;
            var labels = new List<string>();
            foreach (var status in pair.Key.Statuses)
                labels.Add($"{BattleStatusRules.Name(status.Effect)} {Mathf.CeilToInt(status.Remaining)} s");
            return string.Join(" · ", labels);
        }
        return "";
    }
    public IReadOnlyList<BattleItem> Items
    {
        get
        {
            var result = new List<BattleItem>();
            if (player != null && player.BattleInventory != null)
                foreach (var pair in player.BattleInventory.Snapshot())
                    if (pair.Key != null && pair.Value > 0) result.Add(pair.Key);
            return result;
        }
    }
    public int ItemCount(BattleItem item) => player?.BattleInventory?.Count(item) ?? 0;

    private bool CanUseEnvironment(BattleEnvironmentObject element) => element != null && element.isActiveAndEnabled &&
        (element.IsElementalSurface || !element.oncePerBattle || !usedEnvironment.Contains(element));

    private bool CanTargetEnvironment(BattleEnvironmentObject element, BattleAbility ability) => CanUseEnvironment(element) &&
        element.CanTarget(ability) && (!element.IsElementalSurface || terrain.CanReact(element, ability.element));

    private IEnumerator ResolveEnvironment(BattleEnvironmentObject element, BaseCharacter actor, BattleAbility triggerAbility)
    {
        EnsureMotion();
        var target = sequence.Targets.Count > 0 ? CharacterFor(sequence.Targets[0]) : null;
        bool applied = false;
        Show(WorldBattleHud.Page.Waiting, element.displayName);
        if (actor != null && target != null)
        {
            System.Action impact = () =>
            {
                if (element == null || !element.isActiveAndEnabled) return;
                var previous = new HashSet<BattleParticipant>();
                foreach (var participant in sequence.Targets) if (participant.IsBroken) previous.Add(participant);
                var amounts = sequence.ApplyCommand();
                applied = true;
                if (triggerAbility == null) sequence.CurrentActor.RestoreMana(BattleTurnSequence.BasicAttackMana);
                if (sequence.IsAlly(sequence.CurrentActor) && amounts.Exists(n => n > 0))
                    comboMeter.Add(triggerAbility == null ? basicComboGain : abilityComboGain);
                if (element.oncePerBattle) usedEnvironment.Add(element);
                SyncVitals();
                for (int i = 0; i < amounts.Count; i++)
                {
                    var participant = sequence.Targets[i];
                    var character = CharacterFor(participant);
                    if (character == null) continue;
                    motion.ShowImpact(character, sequence.CurrentEffect, amounts[i], participant.IsDefeated,
                        (Vector2)(element.transform.position - character.transform.position));
                    if (participant.IsBroken && !previous.Contains(participant)) motion.ShowNotice(character, "¡Ruptura!");
                }
                try { element.onActivated?.Invoke(); }
                catch (System.Exception ex) { Debug.LogException(ex); }
                Show(WorldBattleHud.Page.Waiting, element != null ? element.displayName : "Entorno");
            };
            yield return motion.Play(actor, actor, obstacleLayer, triggerAbility != null, impact, .55f, null, false,
                triggerAbility != null ? (BattleEffect?)triggerAbility.effect : null, null, null, element.transform.position);
        }
        if (!applied)
        {
            if (triggerAbility != null) sequence.CurrentActor.RestoreMana(triggerAbility.manaCost);
            sequence.CancelCommand();
            Show(WorldBattleHud.Page.Waiting, "Elemento no disponible");
        }
        yield return new WaitForSeconds(.15f);
        sequence.FinishAttack();
        routine = null;
        PresentTurn();
    }

    public void OpenAbilities()
    {
        if (state == BattleState.PlayerTurn && !selectingTarget)
        {
            menuPage = WorldBattleHud.Page.Abilities;
            comboAvailability = ComboAvailability();
            Show(menuPage, "Elige una habilidad");
        }
    }
    public void OpenItems()
    {
        if (state == BattleState.PlayerTurn && !selectingTarget)
        {
            menuPage = WorldBattleHud.Page.Items;
            Show(menuPage, "Elige un objeto");
        }
    }
    public void BackToActions()
    {
        if (state == BattleState.PlayerTurn)
        {
            selectingTarget = false;
            ClearEnvironmentTargets();
            menuPage = WorldBattleHud.Page.Actions;
            Show(menuPage, "ATB listo · Elige una acción");
        }
    }

    public void SelectAttack() => SelectCommand(null, null);
    public void SelectAbility(BattleAbility ability)
    {
        if (CanSelectAbility(ability) && ContainsAbility(ability))
            SelectCommand(ability, null);
    }
    private bool ContainsAbility(BattleAbility ability)
    {
        foreach (var known in Abilities) if (known == ability) return true;
        return false;
    }
    public void SelectItem(BattleItem item)
    {
        if (ItemCount(item) > 0) SelectCommand(null, item);
    }

    private void SelectCommand(BattleAbility ability, BattleItem item)
    {
        if (state != BattleState.PlayerTurn || selectingTarget) return;
        selectedAbility = ability;
        selectedItem = item;
        targetIndex = 0;
        selectingTarget = true;
        pointerArmedIndex = -1;
        targetCycleDirection = TargetDirection();
        targetOpenedFrame = Time.frameCount;
        targets.Clear();
        ClearEnvironmentTargets();
        RefreshTargets();
        if (!selectingTarget)
        {
            Show(menuPage, SelectedEffect == BattleEffect.Revive ? "No hay aliados caídos" : "No hay objetivos válidos");
            return;
        }
        menuPage = WorldBattleHud.Page.Target;
        ShowTarget();
    }

    private bool CanChooseCommandActor(BattleParticipant actor) =>
        actor != null && sequence.IsAlly(actor) && !actor.IsBroken && timeGauge.IsReady(actor);

    // Cambiar de personaje conserva las barras de todos los aliados.
    public bool TrySwitchCommandActor(BaseCharacter character)
    {
        if (state != BattleState.PlayerTurn || selectingTarget || menuPage != WorldBattleHud.Page.Actions ||
            character == null) return false;
        foreach (var pair in actors)
        {
            if (pair.Value != character || !CanChooseCommandActor(pair.Key)) continue;
            if (commandActor == pair.Key) return false;
            commandActor = pair.Key;
            selectedAbility = null;
            selectedItem = null;
            ClearEnvironmentTargets();
            targets.Clear();
            targetIndex = 0;
            menuPage = WorldBattleHud.Page.Actions;
            Show(menuPage, commandActor.Data.characterName + " · Elige una acción");
            return true;
        }
        return false;
    }

    private void CycleCommandActor()
    {
        if (state != BattleState.PlayerTurn || selectingTarget || menuPage != WorldBattleHud.Page.Actions) return;
        int start = playerParty.IndexOf(CommandingCharacter);
        for (int offset = 1; offset < playerParty.Count; offset++)
            if (TrySwitchCommandActor(playerParty[(start + offset + playerParty.Count) % playerParty.Count])) return;
    }

    private BattleEnvironmentObject SelectedEnvironmentTarget => targetIndex >= targets.Count &&
        targetIndex - targets.Count < environmentTargets.Count ? environmentTargets[targetIndex - targets.Count] : null;
    public BattleEnvironmentObject HighlightedEnvironment => state == BattleState.PlayerTurn && selectingTarget
        ? SelectedEnvironmentTarget : null;

    private void ClearEnvironmentTargets()
    {
        foreach (var element in environmentTargets) if (element != null) element.SetTargetHighlighted(false);
        environmentTargets.Clear();
    }

    private BattleTargetMode SelectedTargetMode => selectedAbility != null ? selectedAbility.target :
        selectedItem != null ? selectedItem.target : BattleTargetMode.Enemy;
    private BattleEffect SelectedEffect => selectedAbility != null ? selectedAbility.effect :
        selectedItem != null ? selectedItem.effect : BattleEffect.Damage;
    private void RefreshTargets()
    {
        var previous = targetIndex >= 0 && targets.Count > targetIndex ? targets[targetIndex] : null;
        var previousEnvironment = SelectedEnvironmentTarget;
        targets.Clear();
        ClearEnvironmentTargets();
        var mode = SelectedTargetMode;
        if (mode == BattleTargetMode.Self || mode == BattleTargetMode.Ally || mode == BattleTargetMode.AllAllies)
        {
            foreach (var ally in sequence.Allies)
                if (ally.CanReceiveFriendlyEffect(SelectedEffect) &&
                    (mode != BattleTargetMode.Self || ally == commandActor)) targets.Add(actors[ally]);
        }
        else if (SelectedEffect != BattleEffect.Revive)
        {
            foreach (var opponent in sequence.Enemies)
                if (!opponent.IsDefeated) targets.Add(actors[opponent]);
            if (selectedItem == null && !(selectedAbility is BattleComboAbility) && (selectedAbility == null ||
                (selectedAbility.target == BattleTargetMode.Enemy && selectedAbility.effect == BattleEffect.Damage)))
                foreach (var element in environmentObjects)
                    if (CanTargetEnvironment(element, selectedAbility)) environmentTargets.Add(element);
        }
        int previousIndex = previous != null ? targets.IndexOf(previous) : -1;
        if (previousEnvironment != null && environmentTargets.Contains(previousEnvironment))
            previousIndex = targets.Count + environmentTargets.IndexOf(previousEnvironment);
        targetIndex = Mathf.Max(0, previousIndex);
        if (targets.Count + environmentTargets.Count == 0)
        {
            selectingTarget = false;
            menuPage = WorldBattleHud.Page.Actions;
        }
    }

    private void ShowTarget()
    {
        var environment = SelectedEnvironmentTarget;
        foreach (var element in environmentTargets) if (element != null) element.SetTargetHighlighted(element == environment);
        string action = selectedAbility != null ? selectedAbility.displayName : selectedItem != null ? selectedItem.displayName : "Atacar";
        string target = SelectedTargetMode == BattleTargetMode.AllEnemies
            ? "Todos los enemigos" : SelectedTargetMode == BattleTargetMode.AllAllies
            ? "Todos los aliados" : environment != null ? environment.displayName : targets[targetIndex].characterData.characterName;
        Show(WorldBattleHud.Page.Target, $"{action} · {target}");
    }
    public void CycleTarget(int delta)
    {
        int count = targets.Count + environmentTargets.Count;
        if (!selectingTarget || count < 2 ||
            (SelectedTargetMode == BattleTargetMode.AllEnemies || SelectedTargetMode == BattleTargetMode.AllAllies)) return;
        pointerArmedIndex = -1;
        targetIndex = (targetIndex + delta % count + count) % count;
        ShowTarget();
    }
    private static int TargetDirection()
    {
        float axis = Input.GetAxisRaw("Horizontal");
        if (axis > .6f) return 1;
        if (axis < -.6f) return -1;
        float vertical = Input.GetAxisRaw("Vertical");
        return vertical > .6f ? -1 : vertical < -.6f ? 1 : 0;
    }

    // Los controles del HUD tienen prioridad sobre los personajes del mundo.
    private static bool TryGetCombatPointer(out Vector2 point)
    {
        point = default;
        bool touch = Input.touchCount > 0;
        if (touch)
        {
            var press = Input.GetTouch(0);
            if (press.phase != TouchPhase.Began) return false;
            point = press.position;
        }
        else
        {
            if (!Input.GetMouseButtonDown(0)) return false;
            point = Input.mousePosition;
        }

        if (EventSystem.current != null)
        {
            var pointer = new PointerEventData(EventSystem.current) { position = point };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            foreach (var hit in hits) if (hit.module is GraphicRaycaster) return false;
        }
        return true;
    }

    private void HandleCommandActorPointer()
    {
        if (menuPage != WorldBattleHud.Page.Actions || !TryGetCombatPointer(out var point)) return;
        var characters = new List<BaseCharacter>(actors.Values);
        var camera = Camera.main;
        if (camera == null) return;
        float tolerance = Mathf.Clamp(Screen.height / 40f, 12f, 36f);
        for (int pass = 0; pass < 2; pass++)
        {
            float best = float.PositiveInfinity;
            int picked = -1;
            for (int i = 0; i < characters.Count; i++)
            {
                var character = characters[i];
                if (character == null || !character.gameObject.activeInHierarchy) continue;
                var sprite = character.GetComponentInChildren<SpriteRenderer>();
                if (sprite != null && sprite.enabled)
                    ScorePointerBounds(camera, sprite.bounds, point, pass == 0 ? 0 : tolerance, i, ref best, ref picked);
            }
            if (picked >= 0)
            {
                TrySwitchCommandActor(characters[picked]);
                return;
            }
        }
    }

    // Durante la selección de objetivos, el clic conserva su función de apuntar.
    private void HandlePointerTarget()
    {
        if (SelectedTargetMode == BattleTargetMode.AllEnemies || SelectedTargetMode == BattleTargetMode.AllAllies ||
            !TryGetCombatPointer(out var point)) return;
        var camera = Camera.main;
        if (camera == null) return;
        // Primero se prueban los límites visibles. El margen facilita tocar sprites pequeños.
        float tolerance = Mathf.Clamp(Screen.height / 40f, 12f, 36f);
        for (int pass = 0; pass < 2; pass++)
        {
            float best = float.PositiveInfinity;
            int picked = -1;
            float margin = pass == 0 ? 0 : tolerance;
            for (int i = 0; i < targets.Count; i++)
            {
                var character = targets[i];
                if (character == null || !character.gameObject.activeInHierarchy) continue;
                var sprite = character.GetComponentInChildren<SpriteRenderer>();
                if (sprite != null && sprite.enabled)
                    ScorePointerBounds(camera, sprite.bounds, point, margin, i, ref best, ref picked);
            }
            for (int i = 0; i < environmentTargets.Count; i++)
            {
                var element = environmentTargets[i];
                if (element == null || !element.isActiveAndEnabled) continue;
                foreach (var sprite in element.GetComponentsInChildren<SpriteRenderer>())
                    if (sprite.enabled)
                        ScorePointerBounds(camera, sprite.bounds, point, margin, targets.Count + i, ref best, ref picked);
                foreach (var collider in element.GetComponentsInChildren<Collider2D>())
                    if (collider.enabled)
                        ScorePointerBounds(camera, collider.bounds, point, margin, targets.Count + i, ref best, ref picked);
            }
            if (picked >= 0)
            {
                SelectPointerTarget(picked);
                return;
            }
        }
    }

    private static void ScorePointerBounds(Camera camera, Bounds bounds, Vector2 point, float margin,
        int index, ref float best, ref int picked)
    {
        Vector3 min = bounds.min, max = bounds.max;
        Vector2 screenMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 screenMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int x = 0; x < 2; x++)
        for (int y = 0; y < 2; y++)
        {
            var projected = camera.WorldToScreenPoint(new Vector3(x == 0 ? min.x : max.x,
                y == 0 ? min.y : max.y, bounds.center.z));
            if (projected.z <= 0) return;
            screenMin = Vector2.Min(screenMin, projected);
            screenMax = Vector2.Max(screenMax, projected);
        }
        var rect = Rect.MinMaxRect(screenMin.x - margin, screenMin.y - margin,
            screenMax.x + margin, screenMax.y + margin);
        if (!rect.Contains(point)) return;
        float distance = (point - rect.center).sqrMagnitude;
        if (distance >= best) return;
        best = distance;
        picked = index;
    }

    private void SelectPointerTarget(int index)
    {
        if (!selectingTarget || index < 0 || index >= targets.Count + environmentTargets.Count) return;
        if (pointerArmedIndex == index && targetIndex == index)
        {
            pointerArmedIndex = -1;
            ConfirmAttack();
            return;
        }
        pointerArmedIndex = index;
        SelectTargetIndex(index);
    }

    private void SelectTargetIndex(int index)
    {
        if (!selectingTarget || index < 0 || index >= targets.Count + environmentTargets.Count || index == targetIndex) return;
        targetIndex = index;
        ShowTarget();
    }
    public bool IsTargetHighlighted(BaseCharacter character)
    {
        if (character == null || state != BattleState.PlayerTurn || !selectingTarget || targets.Count == 0) return false;
        bool all = SelectedTargetMode == BattleTargetMode.AllEnemies || SelectedTargetMode == BattleTargetMode.AllAllies;
        return all ? targets.Contains(character) : targetIndex >= 0 && targetIndex < targets.Count && targets[targetIndex] == character;
    }
    public bool CanCycle => selectingTarget && targets.Count + environmentTargets.Count > 1 &&
        SelectedTargetMode != BattleTargetMode.AllEnemies && SelectedTargetMode != BattleTargetMode.AllAllies;

    public void CancelAttack() => BackToActions();
    public void ConfirmAttack()
    {
        if (state != BattleState.PlayerTurn || !selectingTarget || targets.Count + environmentTargets.Count == 0) return;
        if ((selectedItem != null && ItemCount(selectedItem) <= 0) ||
            (selectedAbility != null && (!CanSelectAbility(selectedAbility) || !ContainsAbility(selectedAbility))))
        {
            BackToActions();
            Show(menuPage, "La acción ya no está disponible");
            return;
        }
        var environment = SelectedEnvironmentTarget;
        if (environment != null)
        {
            if (!CanTargetEnvironment(environment, selectedAbility))
            {
                RefreshTargets();
                if (selectingTarget) ShowTarget();
                return;
            }
            var ability = selectedAbility;
            if (environment.IsElementalSurface)
            {
                if (!ActivateReady(commandActor) || !sequence.BeginTerrainAction(ability)) return;
                selectingTarget = false;
                ClearEnvironmentTargets();
                menuPage = WorldBattleHud.Page.Actions;
                state = BattleState.Busy;
                routine = StartCoroutine(ResolveTerrain(environment, CommandCharacter, ability));
                return;
            }
            if (!ActivateReady(commandActor) || !sequence.BeginEnvironmentAction(environment, ability)) return;
            selectingTarget = false;
            ClearEnvironmentTargets();
            menuPage = WorldBattleHud.Page.Actions;
            state = BattleState.Busy;
            routine = StartCoroutine(ResolveEnvironment(environment, CommandCharacter, ability));
            return;
        }
        BattleParticipant target = null;
        foreach (var pair in actors) if (pair.Value == targets[targetIndex]) { target = pair.Key; break; }
        var combo = selectedAbility as BattleComboAbility;
        var partner = combo != null ? FindComboPartner(combo) : null;
        if (target == null || (SelectedEffect == BattleEffect.Revive ? !target.IsDefeated : target.IsDefeated) || !ActivateReady(commandActor)) return;
        if (combo != null)
        {
            bool reserved = timeGauge.Consume(partner);
            if (!reserved || !partner.SpendMana(combo.partnerManaCost))
            {
                if (reserved) timeGauge.RefundReady(partner);
                timeGauge.RefundReady(commandActor);
                sequence.ReleaseTimedActor();
                PresentTurn();
                return;
            }
        }
        if (!sequence.BeginCommand(BattleState.PlayerTurn, selectedAbility, selectedItem, target))
        {
            if (combo != null)
            {
                partner.RestoreMana(combo.partnerManaCost);
                timeGauge.RefundReady(partner);
            }
            timeGauge.RefundReady(commandActor);
            sequence.ReleaseTimedActor();
            BackToActions();
            PresentTurn();
            return;
        }
        if (combo != null) comboMeter.Spend(combo.comboCost);
        if (selectedItem != null) player.BattleInventory.Consume(selectedItem);
        if (enemyParty.Contains(targets[targetIndex])) enemy = targets[targetIndex];
        selectingTarget = false;
        ClearEnvironmentTargets();
        menuPage = WorldBattleHud.Page.Actions;
        state = BattleState.Busy;
        routine = StartCoroutine(ResolveAction(CommandCharacter, targets[targetIndex], true, selectedAbility, selectedItem, partner));
    }

    public void Defend()
    {
        if (state != BattleState.PlayerTurn || selectingTarget || !ActivateReady(commandActor)) return;
        var defender = sequence.CurrentActor;
        float staminaBefore = defender.Stamina;
        if (!sequence.Defend()) return;
        float restored = defender.Stamina - staminaBefore;
        if (restored > 0 && actors.TryGetValue(defender, out var character) && character != null)
        {
            EnsureMotion();
            motion.ShowNotice(character, $"+{restored:0.##} aguante");
        }
        menuPage = WorldBattleHud.Page.Actions;
        PresentTurn();
    }

    private IEnumerator ResolveTerrain(BattleEnvironmentObject surface, BaseCharacter actor, BattleAbility ability)
    {
        EnsureMotion();
        bool applied = false;
        Show(WorldBattleHud.Page.Waiting, ability.displayName + " · " + surface.displayName);
        if (actor != null && surface != null)
        {
            ActionVisualActor = actor;
            try
            {
                yield return motion.Play(actor, actor, obstacleLayer, true, () =>
                {
                    if (!CanTargetEnvironment(surface, ability) || !terrain.React(surface, ability.element, out string reaction)) return;
                    applied = sequence.ApplyTerrainAction();
                    if (applied && sequence.IsAlly(sequence.CurrentActor)) comboMeter.Add(abilityComboGain);
                    Show(WorldBattleHud.Page.Waiting, reaction);
                }, .55f, null, false, ability.effect, null, null, surface.transform.position);
            }
            finally { ActionVisualActor = null; }
        }
        if (!applied)
        {
            sequence.CurrentActor.RestoreMana(ability.manaCost);
            sequence.CancelCommand();
            Show(WorldBattleHud.Page.Waiting, "Superficie no disponible");
        }
        SyncVitals();
        yield return new WaitForSeconds(.3f);
        sequence.FinishAttack();
        routine = null;
        PresentTurn();
    }

    private bool TryEnemyTransformation()
    {
        foreach (var owner in sequence.Enemies)
        {
            // La entrada permanece hasta el final del encuentro incluso si la forma expira.
            if (!actors.TryGetValue(owner, out var view) || !view || battleForms.ContainsKey(view) ||
                !view.TryGetComponent<BattleForm>(out var form) || !form.ShouldTransform(owner)) continue;
            state = BattleState.Busy;
            routine = StartCoroutine(TransformActor(view, owner, form, false));
            return true;
        }
        return false;
    }

    private IEnumerator TransformActor(BaseCharacter view, BattleParticipant owner, BattleForm form, bool manual)
    {
        ActionVisualActor = view;
        Show(WorldBattleHud.Page.Waiting, $"{owner.Data.characterName} se transforma");
        view.StopActionAnimation();
        if (manual) sequence.ApplyCommand();
        float seconds = form.Begin(obstacleLayer, owner);
        if (form.Active) battleForms[view] = form;
        yield return new WaitForSeconds(seconds);
        ActionVisualActor = null;
        if (manual) sequence.FinishAttack();
        routine = null;
        PresentTurn();
    }

    private IEnumerator ResolveAction(BaseCharacter attacker, BaseCharacter target, bool playerAttacks,
        BattleAbility actionAbility, BattleItem actionItem, BattleParticipant comboPartner = null)
    {
        if (actionAbility && actionAbility.effect == BattleEffect.Transform)
        {
            yield return TransformActor(attacker, sequence.CurrentActor, attacker.GetComponent<BattleForm>(), true);
            yield break;
        }
        if (!playerAttacks) yield return new WaitForSeconds(.3f);
        var combo = actionAbility as BattleComboAbility;
        if (combo != null && (attacker == null || target == null || CharacterFor(comboPartner) == null))
        {
            RefundCombo(combo, comboPartner);
            sequence.CurrentActor.RestoreMana(combo.manaCost);
            sequence.CancelCommand();
            sequence.FinishAttack();
            routine = null;
            PresentTurn();
            yield break;
        }
        if (attacker == null || target == null) yield break;
        string action = actionAbility != null ? actionAbility.displayName : actionItem != null ? actionItem.displayName : "Ataque";
        Show(WorldBattleHud.Page.Waiting, $"{attacker.characterData.characterName} · {action}");
        EnsureMotion();
        if (combo != null)
        {
            var partnerView = CharacterFor(comboPartner);
            ActionVisualActor = partnerView;
            try
            {
                yield return motion.Play(partnerView, target, obstacleLayer, true, () => { }, .4f, null, false,
                    sequence.CurrentEffect, null, null, null, combo.partnerClips);
            }
            finally { ActionVisualActor = null; }
            if (!motion.LastApproachSucceeded)
            {
                RefundCombo(combo, comboPartner);
                sequence.CurrentActor.RestoreMana(combo.manaCost);
                sequence.CancelCommand();
                sequence.FinishAttack();
                routine = null;
                PresentTurn();
                yield break;
            }
        }
        bool canParry = enableParry && !sequence.LastActionMissed && !playerAttacks && playerParty.Contains(target) &&
            sequence.Targets.Count == 1 && sequence.CurrentEffect == BattleEffect.Damage;
        bool canTimeHit = enableTimedBasicHits && !sequence.LastActionMissed && playerAttacks && actionAbility == null && actionItem == null;
        timedHitActive = timedHitOpen = timedHitAttempted = timedHitSucceeded = false;
        if (canParry)
        {
            parryActive = true;
            parryOpen = parryAttempted = parrySucceeded = false;
            hud?.SetParryCue(1);
        }
        var eyes = actionAbility ? attacker.GetComponent<BattleFloatingEyes>() : null;
        System.Action impact = () =>
        {
            if (eyes) eyes.Impact();
            abilityEffects.StopCast(!sequence.LastActionMissed && !(canParry && parrySucceeded));
            if (canTimeHit)
            {
                timedHitActive = timedHitOpen = false;
                hud?.SetTimedHitCue(false);
            }
            if (canParry)
            {
                parryActive = parryOpen = false;
                hud?.SetParryCue(0);
                var defender = sequence.Targets[0];
                float manaBeforeParry = defender.CurrentMana;
                float staminaBeforeParry = defender.Stamina;
                if (parrySucceeded && sequence.ParryCommand())
                {
                    motion.ShowParry(target, attacker, parryVisual);
                    int comboGain = comboMeter.Add(parryComboGain);
                    SyncVitals();
                    float restoredMana = defender.CurrentMana - manaBeforeParry;
                    float restoredStamina = defender.Stamina - staminaBeforeParry;
                    if (restoredMana > 0) motion.ShowImpact(target, BattleEffect.Mana, restoredMana, false, Vector2.down, false);
                    if (restoredStamina > 0) motion.ShowNotice(target, $"+{restoredStamina:0.##} aguante");
                    Show(WorldBattleHud.Page.Waiting, "¡Parry!" +
                        (restoredMana > 0 ? $" · +{restoredMana:0.##} MP" : "") +
                        (restoredStamina > 0 ? $" · +{restoredStamina:0.##} aguante" : "") +
                        (comboGain > 0 ? $" · +{comboGain} combo" : ""));
                    return;
                }
            }
            var actor = sequence.CurrentActor;
            float manaBeforeImpact = actor.CurrentMana;
            bool guarded = canParry && sequence.Targets[0].IsGuarding;
            var previouslyBroken = new HashSet<BattleParticipant>();
            foreach (var participant in sequence.Targets) if (participant.IsBroken) previouslyBroken.Add(participant);
            var amounts = sequence.ApplyCommand();
            if (sequence.LastActionMissed)
            {
                foreach (var participant in sequence.Targets)
                    if (actors.TryGetValue(participant, out var missed) && missed != null) motion.ShowNotice(missed, "Fallo");
                Show(WorldBattleHud.Page.Waiting, "¡Ataque fallido!");
                return;
            }
            int earnedCombo = playerAttacks && combo == null && actionItem == null && amounts.Exists(n => n > 0)
                ? comboMeter.Add(actionAbility == null ? basicComboGain : abilityComboGain) : 0;
            SyncVitals();
            bool brokeStamina = false;
            for (int i = 0; i < amounts.Count && i < sequence.Targets.Count; i++)
            {
                var participant = sequence.Targets[i];
                if (!actors.TryGetValue(participant, out var affected) || affected == null) continue;
                if (sequence.CurrentEffect == BattleEffect.Guard)
                {
                    motion.ShowNotice(affected, "Defensa");
                    continue;
                }
                Vector2 facing = (Vector2)(attacker.transform.position - affected.transform.position);
                abilityEffects.Impact(actionAbility ? actionAbility.visualProfile : null, participant, affected, sequence.CurrentEffect);
                motion.ShowImpact(affected, sequence.CurrentEffect, amounts[i], participant.IsDefeated, facing,
                    !BattleStatusRules.IsStatus(sequence.CurrentEffect), false,
                    actionAbility != null ? actionAbility.hitReaction : BattleHitReaction.Standard);
                if (combo != null && combo.impactPrefab != null)
                {
                    var visual = Instantiate(combo.impactPrefab, affected.transform.position, Quaternion.identity);
                    Destroy(visual, combo.impactLifetime);
                }
                if (participant.IsBroken && !previouslyBroken.Contains(participant))
                {
                    brokeStamina = true;
                    motion.ShowNotice(affected, "¡Ruptura!");
                }
            }
            foreach (var reaction in sequence.ElementEvents)
            {
                if (!actors.TryGetValue(reaction.Target, out var affected) || affected == null) continue;
                motion.ShowNotice(affected, reaction.Name);
                if (reaction.Amount > 0)
                    motion.ShowImpact(affected, reaction.Effect, reaction.Amount, reaction.Target.IsDefeated, Vector2.down, false);
            }
            float attackMana = actionAbility == null && actionItem == null ? actor.CurrentMana - manaBeforeImpact : 0f;
            if (attackMana > 0f)
                motion.ShowImpact(attacker, BattleEffect.Mana, attackMana, false, Vector2.down, false);
            string defenseMessage = guarded ? " · Guardia" : "";
            if (canParry && parryAttempted) defenseMessage = " · Parry fallido" + defenseMessage;
            Show(WorldBattleHud.Page.Waiting, $"{action} · {string.Join(" / ", amounts.ConvertAll(n => n.ToString("0.##")))}" +
                defenseMessage + (brokeStamina ? " · ¡Ruptura!" : "") + (attackMana > 0f ? $" · +{attackMana:0.##} MP" : "") +
                (earnedCombo > 0 ? $" · +{earnedCombo} combo" : ""));
        };
        LayerMask obstacles = obstacleLayer | attacker.characterData.obstacleLayer | target.characterData.obstacleLayer;
        float windup = Mathf.Max(.25f, parryWindupSeconds);
        System.Action<float> timingProgress = null;
        if (canParry)
            timingProgress = progress =>
            {
                parryOpen = progress >= 1 - Mathf.Clamp(parryWindowSeconds / windup, .01f, 1);
                if (!parryAttempted) hud?.SetParryCue(parryOpen ? 2 : 1);
            };
        else if (canTimeHit)
            timingProgress = progress =>
            {
                timedHitActive = true;
                timedHitOpen = progress >= 1 - Mathf.Clamp(timedHitWindowSeconds / .55f, .01f, 1);
                if (!timedHitAttempted) hud?.SetTimedHitCue(timedHitOpen);
            };
        System.Func<bool> followUpReady = canTimeHit
            ? (System.Func<bool>)(() => timedHitSucceeded && sequence.Targets.Count == 1 && !sequence.Targets[0].IsDefeated)
            : null;
        System.Action followUpImpact = canTimeHit ? (System.Action)(() =>
        {
            var actor = sequence.CurrentActor;
            float before = actor.CurrentMana;
            bool wasBroken = sequence.Targets[0].IsBroken;
            float amount = sequence.ApplyBasicFollowUp();
            SyncVitals();
            if (amount > 0f)
            {
                int earnedCombo = comboMeter.Add(doubleHitComboBonus);
                motion.ShowImpact(target, BattleEffect.Damage, amount, sequence.Targets[0].IsDefeated,
                    (Vector2)(attacker.transform.position - target.transform.position));
                if (!wasBroken && sequence.Targets[0].IsBroken) motion.ShowNotice(target, "¡Ruptura!");
                float mana = actor.CurrentMana - before;
                if (mana > 0f) motion.ShowImpact(attacker, BattleEffect.Mana, mana, false, Vector2.down, false);
                Show(WorldBattleHud.Page.Waiting, "¡Golpe doble! · " + amount.ToString("0.##") + (mana > 0 ? " · +" + mana.ToString("0.##") + " MP" : "") +
                    (earnedCombo > 0 ? $" · +{earnedCombo} combo" : ""));
            }
        }) : null;
        var visuals = actionAbility ? actionAbility.visualProfile : null;
        if (visuals)
        {
            bool started = false;
            timingProgress += fraction =>
            {
                if (eyes) eyes.AdvanceCast(fraction);
                if (!started)
                {
                    abilityEffects.Begin(visuals, attacker, sequence.Targets, actors);
                    started = true;
                }
                abilityEffects.Advance(fraction);
            };
        }
        ActionVisualActor = attacker;
        try
        {
        if (eyes) eyes.BeginCast(actionAbility, target.transform);
        var profile = attacker.characterData.battleVisuals;
        bool chargedCast = actionAbility && !actionItem && combo == null &&
            actionAbility.range != BattleActionRange.Melee && profile && profile.castReleasePoint > 0f;
        float preparation = canParry ? windup : chargedCast ? profile.castWindupSeconds : .55f;
        yield return motion.Play(attacker, target, obstacles, actionAbility != null || actionItem != null, impact,
            preparation, timingProgress,
            actionAbility == null && actionItem == null || actionAbility != null && actionAbility.range == BattleActionRange.Melee,
            (actionAbility != null || actionItem != null) && !(visuals && (visuals.castPrefab || visuals.UsesLightning || visuals.UsesPoisonProjectile || visuals.UsesEyes))
                ? (BattleEffect?)sequence.CurrentEffect : null, followUpReady, followUpImpact,
            null, combo != null ? combo.initiatorClips : null,
            chargedCast ? (visuals ? visuals.launchAt : .7f) : -1f);
        }
        finally
        {
            if (eyes) eyes.EndCast();
            abilityEffects.StopCast();
            ActionVisualActor = null;
        }
        timedHitActive = timedHitOpen = false;
        hud?.SetTimedHitCue(false);
        if (!motion.LastApproachSucceeded)
        {
            parryActive = parryOpen = false;
            hud?.SetParryCue(0);
            if (actionAbility != null) sequence.CurrentActor.RestoreMana(actionAbility.manaCost);
            if (combo != null) RefundCombo(combo, comboPartner);
            sequence.CancelCommand();
            SyncVitals();
            Show(WorldBattleHud.Page.Waiting, "No se pudo alcanzar el objetivo");
            yield return new WaitForSeconds(.5f);
        }
        yield return new WaitForSeconds(.15f);
        sequence.FinishAttack();
        routine = null;
        PresentTurn();
    }

    private void RefundCombo(BattleComboAbility combo, BattleParticipant partner)
    {
        if (combo == null) return;
        comboMeter.Add(combo.comboCost);
        if (partner == null) return;
        partner.RestoreMana(combo.partnerManaCost);
        timeGauge.RefundReady(partner);
    }

    private void EnsureMotion()
    {
        if (motion == null) motion = GetComponent<WorldBattleMotion>() ?? gameObject.AddComponent<WorldBattleMotion>();
    }

    // Un intento por ataque. Espacio o el botón del aviso durante la ventana verde.
    public void TryParry()
    {
        if (!parryActive || parryAttempted || Time.timeScale <= 0) return;
        parryAttempted = true;
        parrySucceeded = parryOpen;
        if (!parrySucceeded) hud?.SetParryCue(3);
        else hud?.SetParryCue(0);
    }

    public void TryCombatTiming()
    {
        if (parryActive) { TryParry(); return; }
        if (!timedHitActive || timedHitAttempted || Time.timeScale <= 0) return;
        timedHitAttempted = true;
        timedHitSucceeded = timedHitOpen;
        hud?.SetTimedHitCue(false);
    }

    public void ContinueAfterVictory()
    {
        if (state != BattleState.Won) return;
        RestoreExploration(true);
    }

    private void LateUpdate()
    {
        abilityEffects?.Refresh();
        foreach (var death in deaths) death.Tick(Time.deltaTime);
        for (int i = finishingDeaths.Count - 1; i >= 0; i--)
        {
            var death = finishingDeaths[i];
            death.Tick(Time.deltaTime);
            if (death.Pending) continue;
            death.Release(true);
            finishingDeaths.RemoveAt(i);
        }
    }

    private void ClearDeaths(bool victory)
    {
        // El jugador puede continuar mientras la imagen independiente termina de desaparecer.
        foreach (var death in deaths)
        {
            if (victory && death.FinishAfterVictory) finishingDeaths.Add(death);
            else death.Release(victory);
        }
        deaths.Clear();
    }
    public void ExitAfterDefeat()
    {
        if (state != BattleState.Lost) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void PrepareForSaveLoad()
    {
        if (player != null || hud != null) RestoreExploration(false, false, true);
    }

    public void LoadLastSave() => SaveService.LoadLast();

    private void ClearBattlePoses()
    {
        foreach (var view in actors.Values)
            if (view != null) view.SetBattlePose(null);
    }

    private void RestoreExploration(bool victory, bool restoreCamera = true, bool preserveDefeat = false)
    {
        RestoreForms();
        abilityEffects.Clear();
        ClearDeaths(victory);
        ClearBattlePoses();
        terrain.End();
        terrainActors.Clear();
        ClearEnvironmentTargets();
        ActionVisualActor = null;
        if (!preserveDefeat)
            foreach (var character in actors.Values)
                if (character != null) character.ResetDefeatAnimation();
        parryActive = parryOpen = false;
        timedHitActive = timedHitOpen = timedHitAttempted = timedHitSucceeded = false;
        hud?.SetParryCue(0);
        if (routine != null) StopCoroutine(routine);
        routine = null;
        StopGroupPositioning();
        if (motion != null) { motion.StopPresentation(); motion.ClearEffects(); }
        if (movement != null) movement.StopForBattle();
        if (player != null) player.characterState = CharacterState.Exploration;
        foreach (var member in enemyParty)
        {
            if (member == null) continue;
            if (victory && member.currentHealth <= 0)
            {
                member.characterState = CharacterState.Exploration;
                member.GetComponent<EnemyCombatTrigger>()?.MarkDefeated();
                member.gameObject.SetActive(false);
                continue;
            }
            member.characterState = CharacterState.Exploration;
            // Si el encuentro se interrumpe, recuperamos los participantes que seguían en él.
            if (!victory && entryVitals.TryGetValue(member, out var saved))
            {
                member.currentHealth = saved.x;
                member.currentMana = saved.y;
                if (!member.gameObject.activeSelf) member.gameObject.SetActive(true);
            }
            if (member.agent != null && member.agent.isActiveAndEnabled && member.agent.isOnNavMesh)
            {
                if (enemySpeeds.TryGetValue(member, out float speed)) member.agent.speed = speed;
                member.agent.isStopped = false;
            }
            if (member.gameObject.activeInHierarchy) member.GetComponent<NPCMovementAI>()?.StartAI();
        }
        if (!victory && player != null && entryVitals.TryGetValue(player, out var playerVitals))
        {
            player.currentHealth = playerVitals.x;
            player.currentMana = playerVitals.y;
            if (entryItems != null) player.BattleInventory?.Restore(entryItems);
        }
        foreach (var pair in companions)
        {
            var character = pair.Key;
            if (character == null) continue;
            if (!victory && entryVitals.TryGetValue(character, out var saved))
            {
                character.currentHealth = saved.x;
                character.currentMana = saved.y;
                if (!character.gameObject.activeSelf) character.gameObject.SetActive(true);
            }
            pair.Value.SetVitals(character.currentHealth, character.currentMana);
            character.characterState = CharacterState.Exploration;
            character.GetComponent<PartyFollower>()?.StopFollowing();
        }
        companions.Clear();
        if (player != null && PartyRoster.Members.Count > 0) PartyWorld.Ensure().ResumeAfterBattle();
        // El avatar de exploración debe poder seguir moviéndose tras una victoria del grupo.
        if (victory && player != null && player.currentHealth <= 0) player.currentHealth = 1f;
        if (hud != null) { hud.gameObject.SetActive(false); Destroy(hud.gameObject); }
        hud = null;
        playerParty.Clear();
        enemyParty.Clear();
        actors.Clear();
        targets.Clear();
        entryVitals.Clear();
        enemySpeeds.Clear();
        environmentObjects.Clear();
        usedEnvironment.Clear();
        entryItems = null;
        foreach (var variation in idleVariations) variation.Stop();
        idleVariations.Clear();
        timeGauge.Clear();
        player = enemy = null;
        commandActor = null;
        movement = null;
        selectingTarget = false;
        state = BattleState.Start;
        if (GameManager.Instance != null) GameManager.Instance.ChangeState(GameState.Exploration, restoreCamera);
    }

    private void StopEnemyAgent()
    {
        if (enemy != null && enemy.agent != null && enemy.agent.isActiveAndEnabled && enemy.agent.isOnNavMesh)
        {
            enemy.agent.ResetPath();
            enemy.agent.isStopped = true;
        }
    }
    private void FaceEachOther()
    {
        Vector2 direction = (Vector2)(enemy.transform.position - player.transform.position);
        player.FaceBattleTarget(direction);
        enemy.FaceBattleTarget(-direction);
    }
    private void Show(WorldBattleHud.Page page, string message)
    {
        BaseCharacter shown = state == BattleState.PlayerTurn && selectingTarget
            ? (targetIndex >= 0 && targetIndex < targets.Count ? targets[targetIndex] : null) : enemy;
        if (hud != null) hud.Show(page, message, player, shown, sequence.Player != null && sequence.Player.IsGuarding);
    }
    private void Update()
    {
        // Un NPC o el jugador pueden desaparecer al descargar una escena durante el combate.
        if (hud != null && (player == null || enemy == null))
        {
            RestoreExploration(false);
            return;
        }
        bool waitingForInput = waitWhileSelecting && state == BattleState.PlayerTurn && menuPage != WorldBattleHud.Page.Actions;
        foreach (var pair in actors)
            if (pair.Value != null)
                pair.Value.SetBattlePose(state != BattleState.Won && state != BattleState.Lost &&
                    !pair.Key.IsDefeated ? pair.Key : null, pair.Value == ActionVisualActor);
        foreach (var variation in idleVariations)
        {
            bool busy = state == BattleState.Busy || state == BattleState.EnemyTurn;
            bool involved = busy && (variation.Actor == sequence.CurrentActor || sequence.Targets.Contains(variation.Actor));
            variation.Tick(timeGauge, !involved && (busy || state == BattleState.Charging || state == BattleState.PlayerTurn),
                waitingForInput ? 0f : Time.deltaTime);
        }
        if ((parryActive || timedHitActive) && Input.GetKeyDown(KeyCode.Space)) TryCombatTiming();
        if (state == BattleState.Charging || state == BattleState.PlayerTurn)
        {
            // En modo activo los menús mantienen el reloj en marcha. Las animaciones
            // serializan los impactos y detienen el reloj hasta terminar.
            if (TryEnemyTransformation()) return;
            bool waiting = waitingForInput;
            if (!waiting && Time.deltaTime > 0)
            {
                foreach (var pair in battleForms)
                    if (pair.Value && pair.Value.Advance(Time.deltaTime) && pair.Key == CommandingCharacter)
                        BackToActions();
                terrain.Advance(Time.deltaTime, terrainActors, TerrainPosition);
                if (terrain.DamageTicks.Count > 0)
                {
                    EnsureMotion();
                    foreach (var tick in terrain.DamageTicks)
                        if (actors.TryGetValue(tick.Target, out var affected) && affected != null)
                            motion.ShowImpact(affected, BattleEffect.Burn, tick.Amount, tick.Target.IsDefeated, Vector2.down, false, true);
                    SyncVitals();
                    if (sequence.CheckTerrainOutcome()) { PresentTurn(); return; }
                }
                if (sequence.AdvanceTime(Time.deltaTime, timeGauge))
                {
                    PresentTurn();
                    if (state == BattleState.Won || state == BattleState.Lost) return;
                }
            }
            if (state == BattleState.Charging && timeGauge.NextReady(sequence.IsAlly) != null) PresentTurn();
            var next = timeGauge.NextReady(actor => !sequence.IsAlly(actor));
            if (!waiting && Time.deltaTime > 0 && next != null) StartReadyEnemy(next);
        }
        hud?.RefreshTimeGauges();
        if (state == BattleState.PlayerTurn && menuPage == WorldBattleHud.Page.Abilities)
        {
            int availability = ComboAvailability();
            if (availability != comboAvailability)
            {
                comboAvailability = availability;
                Show(menuPage, "Elige una habilidad");
            }
        }
        if (state != BattleState.PlayerTurn) return;
        if (!selectingTarget)
        {
            HandleCommandActorPointer();
            if (Input.GetKeyDown(KeyCode.Tab)) CycleCommandActor();
            if (Input.GetButtonDown("Cancel") && menuPage != WorldBattleHud.Page.Actions) BackToActions();
            return;
        }
        if (Time.frameCount == targetOpenedFrame) return;
        HandlePointerTarget();
        int direction = TargetDirection();
        if (direction != targetCycleDirection)
        {
            targetCycleDirection = direction;
            if (direction != 0 && CanCycle) CycleTarget(direction);
        }
        if (Input.GetButtonDown("Cancel")) CancelAttack();
        else if (Input.GetButtonDown("Submit") || Input.GetKeyDown(KeyCode.KeypadEnter)) ConfirmAttack();
    }
    private Vector2? TerrainPosition(BattleParticipant actor) =>
        actors.TryGetValue(actor, out var character) && character != null ? (Vector2?)character.transform.position : null;
    private void OnSceneUnloaded(Scene scene)
    {
        if (hud != null && (player == null || enemy == null))
        {
            // La cámara de la escena entrante todavía puede no existir.
            cameraRestorePending = true;
            RestoreExploration(false, false);
            StartCoroutine(RestoreCameraIfSceneRemainsLoaded());
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!cameraRestorePending) return;
        cameraRestorePending = false;
        StartCoroutine(RestoreCameraAfterSceneLoad());
    }

    private IEnumerator RestoreCameraAfterSceneLoad()
    {
        yield return null;
        if (isActiveAndEnabled && state == BattleState.Start && GameManager.Instance != null &&
            GameManager.Instance.currentState == GameState.Exploration)
            CameraController.Instance?.SetPlayerCameraFollow();
    }

    private IEnumerator RestoreCameraIfSceneRemainsLoaded()
    {
        // Una descarga aditiva puede ocurrir sin que se cargue otra escena.
        yield return null;
        if (!cameraRestorePending || !SceneManager.GetActiveScene().isLoaded ||
            CameraController.Instance == null || BaseCharacter.PlayerInstance == null ||
            FindAnyObjectByType<Unity.Cinemachine.CinemachineCamera>() == null) yield break;
        cameraRestorePending = false;
        if (state == BattleState.Start && GameManager.Instance != null &&
            GameManager.Instance.currentState == GameState.Exploration)
            CameraController.Instance.SetPlayerCameraFollow();
    }
}
