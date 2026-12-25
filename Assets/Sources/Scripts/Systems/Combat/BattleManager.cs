using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public enum BattleState { Start, PlayerTurn, EnemyTurn, Busy, Won, Lost, Charging }

public class BattleManager : Singleton<BattleManager>
{
    public BattleState state;
    public List<BaseCharacter> playerParty = new List<BaseCharacter>();
    public List<BaseCharacter> enemyParty = new List<BaseCharacter>();
    public LayerMask obstacleLayer;
    public float characterRadius = 0.3f;
    [SerializeField] private float battleSpacing = 3f;
    [SerializeField] private string positioningResult;
    [Header("Active Time Battle")]
    [SerializeField, Min(.1f)] private float atbFillSeconds = 4f;
    [SerializeField, Min(1f)] private float atbReferenceSpeed = 3f;
    [Tooltip("Pausa el reloj al abrir habilidades, objetos o selección de objetivo.")]
    [SerializeField] private bool waitWhileSelecting;
    [Header("Parry")]
    [SerializeField] private bool enableParry = true;
    [SerializeField, Min(.25f)] private float parryWindupSeconds = .65f;
    [SerializeField, Min(.05f)] private float parryWindowSeconds = .2f;
    [SerializeField, Min(0)] private float parryCounterMultiplier = .5f;
    private bool parryActive, parryOpen, parryAttempted, parrySucceeded;

    private readonly BattleTurnSequence sequence = new BattleTurnSequence();
    private readonly BattleTimeGauge timeGauge = new BattleTimeGauge();
    private readonly Dictionary<BaseCharacter, float> enemySpeeds = new Dictionary<BaseCharacter, float>();
    private readonly Dictionary<BaseCharacter, Vector2> entryVitals = new Dictionary<BaseCharacter, Vector2>();
    private readonly Dictionary<BattleParticipant, BaseCharacter> actors = new Dictionary<BattleParticipant, BaseCharacter>();
    private readonly List<BaseCharacter> targets = new List<BaseCharacter>();
    private Dictionary<BattleItem, int> entryItems;
    private BaseCharacter player, enemy;
    private PlayerMovementController movement;
    private WorldBattleHud hud;
    private WorldBattleMotion motion;
    private Coroutine routine;
    private bool selectingTarget;
    private int targetIndex;
    private BattleAbility selectedAbility;
    private BattleItem selectedItem;
    private WorldBattleHud.Page menuPage = WorldBattleHud.Page.Actions;
    public BattleTimeGauge TimeGauge => timeGauge;
    public BaseCharacter CharacterFor(BattleParticipant participant) =>
        participant != null && actors.TryGetValue(participant, out var character) ? character : null;

    private void OnEnable() => SceneManager.sceneUnloaded += OnSceneUnloaded;
    private void OnDisable()
    {
        parryActive = parryOpen = false;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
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
        player = BaseCharacter.PlayerInstance;
        enemy = worldEnemy;
        movement = player.GetComponent<PlayerMovementController>();
        playerParty.Clear();
        enemyParty.Clear();
        enemySpeeds.Clear();
        entryVitals.Clear();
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
        positioningResult = "Sin ruta válida";
        bool agentMoving = enemy.agent != null && enemy.agent.isActiveAndEnabled && enemy.agent.isOnNavMesh;
        LayerMask obstacles = obstacleLayer | player.characterData.obstacleLayer | enemy.characterData.obstacleLayer;
        NavMeshPath path = null;
        Vector3 destination = enemy.transform.position;
        var group = enemy.GetComponentInParent<BattleEncounterGroup>();
        var playerSlot = group != null ? group.playerPosition : null;
        var enemySlot = group != null ? group.PositionFor(enemy) : null;
        bool planned = false;
        if (movement != null && agentMoving && (playerSlot != null || enemySlot != null))
        {
            planned = WorldBattlePositioning.TryPlanAt(player, enemy,
                playerSlot != null ? playerSlot.position : player.transform.position,
                enemySlot != null ? enemySlot.position : enemy.transform.position, obstacles, out path, out destination);
        }
        if (!planned && movement != null && agentMoving)
            planned = WorldBattlePositioning.TryPlan(player, enemy, battleSpacing, obstacles, out path, out destination);
        if (planned)
        {
            enemy.agent.speed = enemy.characterData.walkSpeed;
            enemy.agent.isStopped = false;
            bool accepted = enemy.agent.SetDestination(destination);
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
        }

        if (player == null || enemy == null) { routine = null; RestoreExploration(false); yield break; }
        if (movement != null) movement.StopForBattle();
        StopEnemyAgent();
        if (enemy.agent != null) enemy.agent.speed = enemySpeeds[enemy];
        FaceEachOther();
        if (enemyParty.Count > 1) yield return PositionAdditionalEnemies(obstacles);
        if (player == null || enemy == null || hud == null) { routine = null; RestoreExploration(false); yield break; }
        enemyParty.RemoveAll(member => member == null);
        routine = null;
        StartTurns();
    }

    private IEnumerator PositionAdditionalEnemies(LayerMask obstacles)
    {
        var participants = new List<BaseCharacter>(enemyParty) { player };
        for (int i = 1; i < enemyParty.Count; i++)
        {
            var member = enemyParty[i];
            if (member == null || member.agent == null || !member.agent.isActiveAndEnabled || !member.agent.isOnNavMesh) continue;
            var group = member.GetComponentInParent<BattleEncounterGroup>();
            var slot = group != null ? group.PositionFor(member) : null;
            Vector3 destination = member.transform.position;
            bool planned = slot != null && WorldBattlePositioning.TryReservedPosition(member, player, participants, slot.position, obstacles, out destination);
            if (!planned && !WorldBattlePositioning.TryPlanAdditional(member, player, participants, battleSpacing, obstacles, out destination)) continue;
            var agent = member.agent;
            agent.speed = member.characterData.walkSpeed;
            agent.isStopped = false;
            bool accepted = agent.SetDestination(destination);
            float elapsed = 0;
            while (accepted && member != null && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && elapsed < 4f)
            {
                if (!agent.pathPending && (Vector2.Distance(member.transform.position, destination) < .25f ||
                    (elapsed > .3f && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete)))) break;
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.isStopped = true;
                if (member != null && enemySpeeds.TryGetValue(member, out float speed)) agent.speed = speed;
            }
            if (member != null && player != null)
                member.FaceBattleTarget((Vector2)(player.transform.position - member.transform.position));
        }
    }


    private void StartTurns()
    {
        selectingTarget = false;
        actors.Clear();
        var p = new BattleParticipant(player.characterData, player.currentHealth, player.currentMana);
        actors[p] = player;
        var opponents = new List<BattleParticipant>();
        foreach (var member in enemyParty)
        {
            var participant = new BattleParticipant(member.characterData, member.currentHealth, member.currentMana);
            opponents.Add(participant);
            actors[participant] = member;
        }
        if (!sequence.StartTimedBattle(p, opponents)) { RestoreExploration(false); return; }
        timeGauge.Initialize(p, sequence.Enemies, atbFillSeconds, atbReferenceSpeed);
        menuPage = WorldBattleHud.Page.Actions;
        hud?.BuildTimeGauges(timeGauge.Participants);
        PresentTurn();
    }

    private void SyncVitals()
    {
        foreach (var pair in actors)
            if (pair.Value != null)
            {
                pair.Value.currentHealth = pair.Key.CurrentHealth;
                pair.Value.currentMana = pair.Key.CurrentMana;
            }
    }

    private void PresentTurn()
    {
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
            Show(state == BattleState.Won ? WorldBattleHud.Page.Won : WorldBattleHud.Page.Lost,
                state == BattleState.Won ? "VICTORIA" : "DERROTA");
            return;
        }
        if (state != BattleState.Charging) return;
        enemy = actors[sequence.Enemy];
        if (timeGauge.IsReady(sequence.Player))
        {
            state = BattleState.PlayerTurn;
            if (selectingTarget)
            {
                RefreshTargets();
                if (selectingTarget) { ShowTarget(); return; }
            }
            Show(menuPage, menuPage == WorldBattleHud.Page.Abilities ? "Elige una habilidad" :
                menuPage == WorldBattleHud.Page.Items ? "Elige un objeto" : "ATB listo · Elige una acción");
        }
        else Show(WorldBattleHud.Page.Waiting, sequence.Player.IsStunned ? "Aturdido · ATB bloqueado" : "Cargando ATB");
    }

    private void PresentStatusTicks()
    {
        foreach (var tick in sequence.StatusTicks)
        {
            if (actors.TryGetValue(tick.Target, out var affected) && affected != null)
            {
                EnsureMotion();
                motion.ShowImpact(affected, tick.Effect, tick.Amount, tick.Target.IsDefeated, Vector2.down, false, true);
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
        if (!ActivateReady(participant)) return;
        var attacker = actors[participant];
        enemy = attacker;
        var ability = ChooseEnemyAbility(sequence.CurrentActor, sequence.Player);
        if (!sequence.BeginCommand(BattleState.EnemyTurn, ability, null, sequence.Player))
        {
            ability = null;
            if (!sequence.BeginAttack(BattleState.EnemyTurn)) return;
        }
        state = BattleState.Busy;
        Show(WorldBattleHud.Page.Waiting, $"{attacker.characterData.characterName} prepara su acción");
        routine = StartCoroutine(ResolveAction(attacker, player, false, ability, null));
    }

    private static BattleAbility ChooseEnemyAbility(BattleParticipant actor, BattleParticipant target)
    {
        if (actor.CurrentMana <= 0 || actor.Data.abilities == null ||
            Random.value < actor.Data.basicAttackChance) return null;
        var candidates = new List<BattleAbility>();
        foreach (var ability in actor.Data.abilities)
            if (ability != null && ability.target != BattleTargetMode.Self && ability.manaCost <= actor.CurrentMana &&
                (ability.effect == BattleEffect.Damage ||
                 (BattleStatusRules.IsStatus(ability.effect) && !target.HasStatus(ability.effect))))
                candidates.Add(ability);
        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }

    public IReadOnlyList<BattleAbility> Abilities => player != null ? player.characterData.abilities : null;
    public float PlayerMana => sequence.Player != null ? sequence.Player.CurrentMana : 0f;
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

    public void OpenAbilities()
    {
        if (state == BattleState.PlayerTurn && !selectingTarget)
        {
            menuPage = WorldBattleHud.Page.Abilities;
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
            menuPage = WorldBattleHud.Page.Actions;
            Show(menuPage, "ATB listo · Elige una acción");
        }
    }

    public void SelectAttack() => SelectCommand(null, null);
    public void SelectAbility(BattleAbility ability)
    {
        if (ability != null && Abilities != null && ContainsAbility(ability) && ability.manaCost <= sequence.Player.CurrentMana)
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
        targets.Clear();
        var mode = ability != null ? ability.target : item != null ? BattleTargetMode.Self : BattleTargetMode.Enemy;
        if (mode == BattleTargetMode.Self) targets.Add(player);
        else
            foreach (var opponent in sequence.Enemies)
                if (!opponent.IsDefeated) targets.Add(actors[opponent]);
        if (targets.Count == 0) return;
        targetIndex = 0;
        selectingTarget = true;
        menuPage = WorldBattleHud.Page.Target;
        ShowTarget();
    }

    private void RefreshTargets()
    {
        var previous = targets.Count > targetIndex ? targets[targetIndex] : null;
        targets.Clear();
        if (selectedItem != null || (selectedAbility != null && selectedAbility.target == BattleTargetMode.Self))
            targets.Add(player);
        else
            foreach (var opponent in sequence.Enemies)
                if (!opponent.IsDefeated) targets.Add(actors[opponent]);
        targetIndex = Mathf.Max(0, targets.IndexOf(previous));
        if (targets.Count == 0)
        {
            selectingTarget = false;
            menuPage = WorldBattleHud.Page.Actions;
        }
    }

    private void ShowTarget()
    {
        string action = selectedAbility != null ? selectedAbility.displayName : selectedItem != null ? selectedItem.displayName : "Atacar";
        string target = selectedAbility != null && selectedAbility.target == BattleTargetMode.AllEnemies
            ? "Todos los enemigos" : targets[targetIndex].characterData.characterName;
        Show(WorldBattleHud.Page.Target, $"{action} · {target}");
    }
    public void CycleTarget(int delta)
    {
        if (!selectingTarget || targets.Count < 2 ||
            (selectedAbility != null && selectedAbility.target == BattleTargetMode.AllEnemies)) return;
        targetIndex = (targetIndex + delta % targets.Count + targets.Count) % targets.Count;
        ShowTarget();
    }
    public bool CanCycle => selectingTarget && targets.Count > 1 &&
        (selectedAbility == null || selectedAbility.target != BattleTargetMode.AllEnemies);

    public void CancelAttack() => BackToActions();
    public void ConfirmAttack()
    {
        if (state != BattleState.PlayerTurn || !selectingTarget || targets.Count == 0 ||
            (selectedItem != null && ItemCount(selectedItem) <= 0) ||
            (selectedAbility != null && selectedAbility.manaCost > sequence.Player.CurrentMana)) return;
        BattleParticipant target = null;
        foreach (var pair in actors) if (pair.Value == targets[targetIndex]) { target = pair.Key; break; }
        if (target == null || target.IsDefeated || !ActivateReady(sequence.Player)) return;
        if (!sequence.BeginCommand(BattleState.PlayerTurn, selectedAbility, selectedItem, target)) return;
        if (selectedItem != null) player.BattleInventory.Consume(selectedItem);
        if (targets[targetIndex] != player) enemy = targets[targetIndex];
        selectingTarget = false;
        menuPage = WorldBattleHud.Page.Actions;
        state = BattleState.Busy;
        routine = StartCoroutine(ResolveAction(player, targets[targetIndex], true, selectedAbility, selectedItem));
    }

    public void Defend()
    {
        if (state != BattleState.PlayerTurn || selectingTarget || !ActivateReady(sequence.Player) || !sequence.Defend()) return;
        menuPage = WorldBattleHud.Page.Actions;
        PresentTurn();
    }

    private IEnumerator ResolveAction(BaseCharacter attacker, BaseCharacter target, bool playerAttacks,
        BattleAbility actionAbility, BattleItem actionItem)
    {
        if (!playerAttacks) yield return new WaitForSeconds(.3f);
        if (attacker == null || target == null) yield break;
        string action = actionAbility != null ? actionAbility.displayName : actionItem != null ? actionItem.displayName : "Ataque";
        Show(WorldBattleHud.Page.Waiting, $"{attacker.characterData.characterName} · {action}");
        EnsureMotion();
        if (actionAbility != null || actionItem != null)
            motion.ShowCast(attacker, sequence.CurrentEffect);
        bool canParry = enableParry && !playerAttacks && target == player && sequence.CurrentEffect == BattleEffect.Damage;
        if (canParry)
        {
            parryActive = true;
            parryOpen = parryAttempted = parrySucceeded = false;
            hud?.SetParryCue(1);
        }
        bool countered = false;
        float counterAmount = 0;
        System.Action impact = () =>
        {
            if (canParry)
            {
                parryActive = parryOpen = false;
                hud?.SetParryCue(0);
                float manaBeforeParry = sequence.Player.CurrentMana;
                if (parrySucceeded && sequence.ParryCommand(parryCounterMultiplier, out float counterDamage))
                {
                    countered = true;
                    counterAmount = counterDamage;
                    SyncVitals();
                    float restoredMana = sequence.Player.CurrentMana - manaBeforeParry;
                    if (restoredMana > 0) motion.ShowImpact(player, BattleEffect.Mana, restoredMana, false, Vector2.down, false);
                    Show(WorldBattleHud.Page.Waiting, $"¡Parry! · Contraataque {counterDamage:0.##}" +
                        (restoredMana > 0 ? $" · +{restoredMana:0.##} MP" : ""));
                    return;
                }
            }
            var amounts = sequence.ApplyCommand();
            SyncVitals();
            for (int i = 0; i < amounts.Count && i < sequence.Targets.Count; i++)
            {
                var participant = sequence.Targets[i];
                if (!actors.TryGetValue(participant, out var affected) || affected == null) continue;
                Vector2 facing = (Vector2)(attacker.transform.position - affected.transform.position);
                motion.ShowImpact(affected, sequence.CurrentEffect, amounts[i], participant.IsDefeated, facing,
                    !BattleStatusRules.IsStatus(sequence.CurrentEffect));
            }
            Show(WorldBattleHud.Page.Waiting, $"{action} · {string.Join(" / ", amounts.ConvertAll(n => n.ToString("0.##")))}");
        };
        LayerMask obstacles = obstacleLayer | attacker.characterData.obstacleLayer | target.characterData.obstacleLayer;
        float windup = Mathf.Max(.25f, parryWindupSeconds);
        yield return motion.Play(attacker, target, obstacles, actionAbility != null || actionItem != null, impact,
            canParry ? windup : .22f, canParry ? (System.Action<float>)(progress =>
            {
                parryOpen = progress >= 1 - Mathf.Clamp(parryWindowSeconds / windup, .01f, 1);
                if (!parryAttempted) hud?.SetParryCue(parryOpen ? 2 : 1);
            }) : null);
        // La reacción del contraataque empieza cuando termina el sprite de la embestida.
        if (countered && attacker != null && target != null)
            motion.ShowImpact(attacker, BattleEffect.Damage, counterAmount, sequence.CurrentActor.IsDefeated,
                (Vector2)(target.transform.position - attacker.transform.position));
        yield return new WaitForSeconds(.15f);
        sequence.FinishAttack();
        routine = null;
        PresentTurn();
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

    public void ContinueAfterVictory()
    {
        if (state == BattleState.Won) RestoreExploration(true);
    }
    public void RetryBattle()
    {
        if (state != BattleState.Lost || player == null) return;
        foreach (var pair in entryVitals)
            if (pair.Key != null)
            {
                pair.Key.currentHealth = pair.Value.x;
                pair.Key.currentMana = pair.Value.y;
                if (pair.Key != player) pair.Key.gameObject.SetActive(true);
            }
        if (entryItems != null) player.BattleInventory?.Restore(entryItems);
        StartTurns();
    }

    private void RestoreExploration(bool victory)
    {
        parryActive = parryOpen = false;
        hud?.SetParryCue(0);
        if (routine != null) StopCoroutine(routine);
        routine = null;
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
        if (hud != null) { hud.gameObject.SetActive(false); Destroy(hud.gameObject); }
        hud = null;
        playerParty.Clear();
        enemyParty.Clear();
        actors.Clear();
        targets.Clear();
        entryVitals.Clear();
        enemySpeeds.Clear();
        entryItems = null;
        timeGauge.Clear();
        player = enemy = null;
        movement = null;
        selectingTarget = false;
        state = BattleState.Start;
        if (GameManager.Instance != null) GameManager.Instance.ChangeState(GameState.Exploration);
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
        BaseCharacter shown = state == BattleState.PlayerTurn && selectingTarget && targets.Count > 0 ? targets[targetIndex] : enemy;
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
        if (parryActive && Input.GetKeyDown(KeyCode.Space)) TryParry();
        if (state == BattleState.Charging || state == BattleState.PlayerTurn)
        {
            // En modo activo los menús mantienen el reloj en marcha. Las animaciones
            // serializan los impactos y detienen el reloj hasta terminar.
            bool waiting = waitWhileSelecting && state == BattleState.PlayerTurn && menuPage != WorldBattleHud.Page.Actions;
            if (!waiting && Time.deltaTime > 0)
            {
                if (sequence.AdvanceTime(Time.deltaTime, timeGauge))
                {
                    PresentTurn();
                    if (state == BattleState.Won || state == BattleState.Lost) return;
                }
            }
            if (state == BattleState.Charging && timeGauge.IsReady(sequence.Player)) PresentTurn();
            var next = timeGauge.NextEnemy(sequence.Player);
            if (!waiting && Time.deltaTime > 0 && next != null) StartReadyEnemy(next);
        }
        hud?.RefreshTimeGauges();
        if (state != BattleState.PlayerTurn || !selectingTarget) return;
        if (Input.GetKeyDown(KeyCode.Escape)) CancelAttack();
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) ConfirmAttack();
    }
    private void OnSceneUnloaded(Scene scene)
    {
        if (hud != null && (player == null || enemy == null)) RestoreExploration(false);
    }
}
