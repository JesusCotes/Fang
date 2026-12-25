using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public enum BattleState { Start, PlayerTurn, EnemyTurn, Busy, Won, Lost }

public class BattleManager : Singleton<BattleManager>
{
    public BattleState state;
    public List<BaseCharacter> playerParty = new List<BaseCharacter>();
    public List<BaseCharacter> enemyParty = new List<BaseCharacter>();
    public LayerMask obstacleLayer;
    public float characterRadius = 0.3f;
    [SerializeField] private float battleSpacing = 3f;
    [SerializeField] private string positioningResult;

    private readonly BattleTurnSequence sequence = new BattleTurnSequence();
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

    private void OnEnable() => SceneManager.sceneUnloaded += OnSceneUnloaded;
    private void OnDisable()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        if (motion != null) motion.StopPresentation();
    }

    public bool CanStartBattle(BaseCharacter worldEnemy)
    {
        var p = BaseCharacter.PlayerInstance;
        return player == null && p != null && worldEnemy != null && p != worldEnemy &&
            p.characterData != null && worldEnemy.characterData != null &&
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
                    member.gameObject.scene == enemy.gameObject.scene && member.characterData != null &&
                    member.currentRole == NPCRole.Enemy && member.currentHealth > 0 &&
                    member.characterState == CharacterState.Exploration)
                    enemyParty.Add(member);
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
        if (movement != null && agentMoving && WorldBattlePositioning.TryPlan(player, enemy,
                battleSpacing, obstacles, out NavMeshPath path, out Vector3 destination))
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
                if (player == null || enemy == null) yield break;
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

        if (player == null || enemy == null) yield break;
        movement?.StopForBattle();
        StopEnemyAgent();
        if (enemy.agent != null) enemy.agent.speed = enemySpeeds[enemy];
        FaceEachOther();
        routine = null;
        StartTurns();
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
        if (!sequence.StartBattle(p, opponents)) { RestoreExploration(false); return; }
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
        foreach (var tick in sequence.StatusTicks)
        {
            if (actors.TryGetValue(tick.Target, out var affected) && affected != null)
            {
                EnsureMotion();
                motion.ShowImpact(affected, BattleEffect.Poison, tick.Amount, tick.Target.IsDefeated, Vector2.down, false);
            }
        }
        sequence.ClearStatusTicks();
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
            Show(state == BattleState.Won ? WorldBattleHud.Page.Won : WorldBattleHud.Page.Lost,
                state == BattleState.Won ? "VICTORIA" : "DERROTA");
            return;
        }
        bool playerTurn = state == BattleState.PlayerTurn;
        if (!playerTurn) enemy = actors[sequence.CurrentActor];
        else enemy = actors[sequence.Enemy];
        var actor = actors[sequence.CurrentActor];
        Show(playerTurn ? WorldBattleHud.Page.Actions : WorldBattleHud.Page.Waiting,
            $"Ronda {sequence.Round} · Turno de {actor.characterData.characterName}");
        if (!playerTurn)
        {
            BattleAbility ability = ChooseEnemyAbility();
            if (!sequence.BeginCommand(BattleState.EnemyTurn, ability, null, sequence.Player))
                sequence.BeginAttack(BattleState.EnemyTurn);
            state = BattleState.Busy;
            selectedAbility = ability;
            selectedItem = null;
            routine = StartCoroutine(ResolveAction(actor, player, false));
        }
    }

    private BattleAbility ChooseEnemyAbility()
    {
        var actor = sequence.CurrentActor;
        if (actor.Data.abilities == null) return null;
        foreach (var ability in actor.Data.abilities)
            if (ability != null && ability.manaCost <= actor.CurrentMana &&
                (ability.effect == BattleEffect.Damage || ability.effect == BattleEffect.Poison) &&
                ability.target != BattleTargetMode.Self)
                return ability;
        return null;
    }

    public IReadOnlyList<BattleAbility> Abilities => player != null ? player.characterData.abilities : null;
    public float PlayerMana => sequence.Player != null ? sequence.Player.CurrentMana : 0f;
    public int PlayerPoisonTurns => sequence.Player != null ? sequence.Player.PoisonTurns : 0;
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
        if (state == BattleState.PlayerTurn && !selectingTarget) Show(WorldBattleHud.Page.Abilities, "Elige una habilidad");
    }
    public void OpenItems()
    {
        if (state == BattleState.PlayerTurn && !selectingTarget) Show(WorldBattleHud.Page.Items, "Elige un objeto");
    }
    public void BackToActions()
    {
        if (state == BattleState.PlayerTurn) { selectingTarget = false; PresentTurn(); }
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
        ShowTarget();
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
        if (!selectingTarget || targets.Count == 0 || (selectedItem != null && ItemCount(selectedItem) <= 0)) return;
        BattleParticipant target = null;
        foreach (var pair in actors) if (pair.Value == targets[targetIndex]) { target = pair.Key; break; }
        if (!sequence.BeginCommand(BattleState.PlayerTurn, selectedAbility, selectedItem, target)) return;
        if (selectedItem != null) player.BattleInventory.Consume(selectedItem);
        selectingTarget = false;
        state = BattleState.Busy;
        routine = StartCoroutine(ResolveAction(player, targets[targetIndex], true));
    }

    public void Defend()
    {
        if (selectingTarget || !sequence.Defend()) return;
        PresentTurn();
    }

    private IEnumerator ResolveAction(BaseCharacter attacker, BaseCharacter target, bool playerAttacks)
    {
        if (!playerAttacks) yield return new WaitForSeconds(.3f);
        if (attacker == null || target == null) yield break;
        string action = selectedAbility != null ? selectedAbility.displayName : selectedItem != null ? selectedItem.displayName : "Ataque";
        Show(WorldBattleHud.Page.Waiting, $"{attacker.characterData.characterName} · {action}");
        EnsureMotion();
        if (selectedAbility != null || selectedItem != null)
            motion.ShowCast(attacker, sequence.CurrentEffect);
        System.Action impact = () =>
        {
            var amounts = sequence.ApplyCommand();
            SyncVitals();
            for (int i = 0; i < amounts.Count && i < sequence.Targets.Count; i++)
            {
                var participant = sequence.Targets[i];
                if (!actors.TryGetValue(participant, out var affected) || affected == null) continue;
                Vector2 facing = (Vector2)(attacker.transform.position - affected.transform.position);
                motion.ShowImpact(affected, sequence.CurrentEffect, amounts[i], participant.IsDefeated, facing);
            }
            Show(WorldBattleHud.Page.Waiting, $"{action} · {string.Join(" / ", amounts.ConvertAll(n => n.ToString("0.##")))}");
        };
        LayerMask obstacles = obstacleLayer | attacker.characterData.obstacleLayer | target.characterData.obstacleLayer;
        yield return motion.Play(attacker, target, obstacles, selectedAbility != null || selectedItem != null, impact);
        yield return new WaitForSeconds(.15f);
        sequence.FinishAttack();
        routine = null;
        PresentTurn();
    }

    private void EnsureMotion()
    {
        if (motion == null) motion = GetComponent<WorldBattleMotion>() ?? gameObject.AddComponent<WorldBattleMotion>();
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
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (motion != null) { motion.StopPresentation(); motion.ClearEffects(); }
        movement?.StopForBattle();
        if (player != null) player.characterState = CharacterState.Exploration;
        foreach (var member in enemyParty)
        {
            if (member == null) continue;
            if (victory && member.currentHealth <= 0)
            {
                member.GetComponent<EnemyCombatTrigger>()?.MarkDefeated();
                member.gameObject.SetActive(false);
                continue;
            }
            member.characterState = CharacterState.Exploration;
            if (member.agent != null && member.agent.isActiveAndEnabled && member.agent.isOnNavMesh)
            {
                member.agent.speed = enemySpeeds[member];
                member.agent.isStopped = false;
            }
            member.GetComponent<NPCMovementAI>()?.StartAI();
        }
        if (hud != null) { hud.gameObject.SetActive(false); Destroy(hud.gameObject); }
        hud = null;
        playerParty.Clear();
        enemyParty.Clear();
        actors.Clear();
        targets.Clear();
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
        BaseCharacter shown = selectingTarget && targets.Count > 0 ? targets[targetIndex] : enemy;
        if (hud != null) hud.Show(page, message, player, shown, sequence.Player != null && sequence.Player.IsGuarding);
    }
    private void Update()
    {
        if (selectingTarget && Input.GetKeyDown(KeyCode.Escape)) CancelAttack();
        else if (selectingTarget && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) ConfirmAttack();
    }
    private void OnSceneUnloaded(Scene scene)
    {
        if (hud != null && (player == null || enemy == null)) RestoreExploration(false);
    }
}
