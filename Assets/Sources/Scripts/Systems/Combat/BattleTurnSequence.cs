using System.Collections.Generic;
using UnityEngine;

public sealed class BattleParticipant
{
    public CharacterData Data { get; private set; }
    internal void ChangeForm(CharacterData original)
    {
        CurrentHealth = BattleForm.Rescale(CurrentHealth, Data.maxHealth, original.maxHealth);
        CurrentMana = BattleForm.Rescale(CurrentMana, Data.maxMana, original.maxMana);
        float maximum = MaxStamina > 0 && original.useStamina ? original.maxStamina : 0f;
        Stamina = BattleForm.Rescale(Stamina, MaxStamina, maximum);
        MaxStamina = maximum;
        Data = original;
    }
    public float CurrentHealth { get; private set; }
    public float CurrentMana { get; private set; }
    public bool IsDefeated => CurrentHealth <= 0f;
    public bool IsGuarding { get; private set; }
    public float MaxStamina { get; private set; }
    public float Stamina { get; private set; }
    public bool IsBroken => MaxStamina > 0 && Stamina <= 0;
    public bool BreakRecoveryProtected { get; private set; }
    private readonly List<BattleStatus> statuses = new List<BattleStatus>();
    public IReadOnlyList<BattleStatus> Statuses => statuses;
    private float terrainSpeed = 1, terrainAccuracy;
    public bool OnFireTerrain { get; private set; }
    public bool InSteamTerrain { get; private set; }
    public bool OnMudTerrain { get; private set; }
    public void ClearTerrainModifiers()
    {
        terrainSpeed = 1; terrainAccuracy = 0;
        OnFireTerrain = InSteamTerrain = OnMudTerrain = false;
    }
    public void ApplyTerrainModifiers(float speed, float accuracyPenalty, BattleTerrainForm form = BattleTerrainForm.Original)
    {
        terrainSpeed = Mathf.Min(terrainSpeed, Mathf.Clamp(speed, .1f, 1));
        terrainAccuracy = Mathf.Max(terrainAccuracy, Mathf.Clamp01(accuracyPenalty));
        OnFireTerrain |= form == BattleTerrainForm.Fire;
        InSteamTerrain |= form == BattleTerrainForm.Steam;
        OnMudTerrain |= form == BattleTerrainForm.Mud;
    }
    public BattleElement ElementAura { get; private set; }
    public float ElementRemaining { get; private set; }
    public void SetElementAura(BattleElement element, float seconds)
    {
        ElementAura = element;
        ElementRemaining = element == BattleElement.None ? 0 : Mathf.Max(.1f, seconds);
    }
    public float AccuracyPenalty
    {
        get
        {
            var status = statuses.Find(s => s.Effect == BattleEffect.AccuracyDown && s.Remaining > 0);
            return Mathf.Max(terrainAccuracy, status != null ? Mathf.Clamp01(status.Power) : 0);
        }
    }
    public bool IsStunned => HasStatus(BattleEffect.Stun);
    public float ChargeMultiplier
    {
        get
        {
            if (IsStunned) return 0;
            foreach (var status in statuses)
                if (status.Effect == BattleEffect.Slow || status.Effect == BattleEffect.Haste)
                    return status.SpeedMultiplier * terrainSpeed;
            return terrainSpeed;
        }
    }

    public bool HasStatus(BattleEffect effect) => statuses.Exists(s => s.Effect == effect && s.Remaining > 0);

    public float TimeToStatusEvent
    {
        get
        {
            float next = float.PositiveInfinity;
            foreach (var status in statuses) next = Mathf.Min(next, status.TimeToEvent);
            return next;
        }
    }

    public BattleParticipant(CharacterData data, float? startingHealth = null, float? startingMana = null)
    {
        Data = data;
        CurrentHealth = Mathf.Clamp(startingHealth ?? data.maxHealth, 0f, data.maxHealth);
        CurrentMana = Mathf.Clamp(startingMana ?? data.maxMana, 0f, data.maxMana);
    }

    public float TakeDamage(float damage, bool ignoreGuard = false)
    {
        if (IsBroken && damage > 0f) damage *= Mathf.Max(1f, Data.brokenDamageMultiplier);
        if (!ignoreGuard && damage > 0f && ConsumeGuard()) damage *= .5f;
        float applied = Mathf.Min(CurrentHealth, Mathf.Max(0f, damage));
        CurrentHealth -= applied;
        return applied;
    }

    internal void InitializeStamina(bool enabled)
    {
        MaxStamina = enabled && Data.useStamina ? Mathf.Max(0f, Data.maxStamina) : 0f;
        Stamina = MaxStamina;
        BreakRecoveryProtected = false;
    }

    internal void DamageStamina(float amount, bool guarded = false)
    {
        if (MaxStamina <= 0 || IsDefeated || IsBroken || BreakRecoveryProtected || guarded || amount <= 0) return;
        Stamina = Mathf.Max(0f, Stamina - amount);
    }

    public void RestoreStamina(float amount)
    {
        if (MaxStamina <= 0 || IsDefeated || IsBroken) return;
        Stamina = Mathf.Min(MaxStamina, Stamina + Mathf.Max(0f, amount));
    }

    internal void RecoverFromBreak()
    {
        if (!IsBroken) return;
        Stamina = MaxStamina;
        BreakRecoveryProtected = true;
    }

    internal void CommitAction() => BreakRecoveryProtected = false;

    public float Heal(float amount)
    {
        if (IsDefeated) return 0;
        float applied = Mathf.Min(Data.maxHealth - CurrentHealth, Mathf.Max(0, amount));
        CurrentHealth += applied;
        return applied;
    }

    public float Revive(float health)
    {
        if (!IsDefeated || Data.maxHealth <= 0) return 0;
        CurrentHealth = Mathf.Clamp(health, 1f, Mathf.Max(1f, Data.maxHealth));
        statuses.Clear();
        SetElementAura(BattleElement.None, 0);
        IsGuarding = false;
        Stamina = MaxStamina;
        BreakRecoveryProtected = false;
        return CurrentHealth;
    }

    public bool CanReceiveFriendlyEffect(BattleEffect effect) => effect == BattleEffect.Revive ? IsDefeated : !IsDefeated;

    public float RestoreMana(float amount)
    {
        float applied = Mathf.Min(Data.maxMana - CurrentMana, Mathf.Max(0, amount));
        CurrentMana += applied;
        return applied;
    }

    public bool SpendMana(int amount)
    {
        if (amount < 0 || CurrentMana < amount) return false;
        CurrentMana -= amount;
        return true;
    }

    public void Guard()
    {
        IsGuarding = true;
        RestoreStamina(Data.guardStaminaRestore);
    }

    public bool ConsumeGuard()
    {
        bool wasGuarding = IsGuarding;
        IsGuarding = false;
        return wasGuarding;
    }

    public void ApplyStatus(BattleEffect effect, float power, float seconds, float interval, float multiplier)
    {
        if (IsDefeated || !BattleStatusRules.IsStatus(effect)) return;
        if (effect == BattleEffect.Slow && multiplier >= 1) multiplier = .65f;
        if (effect == BattleEffect.Haste && multiplier <= 1) multiplier = 1.5f;
        // Prisa y lentitud se sustituyen entre sí. Reaplicar un estado renueva su duración.
        if (effect == BattleEffect.Slow || effect == BattleEffect.Haste)
            statuses.RemoveAll(s => s.Effect == (effect == BattleEffect.Slow ? BattleEffect.Haste : BattleEffect.Slow));
        var existing = statuses.Find(s => s.Effect == effect);
        if (existing != null) existing.Refresh(power, seconds, interval, multiplier);
        else statuses.Add(new BattleStatus(effect, power, seconds, interval, multiplier));
    }

    public void AdvanceStatuses(float delta, List<BattleTurnSequence.StatusTick> ticks)
    {
        if (delta <= 0 || IsDefeated) return;
        ElementRemaining = Mathf.Max(0, ElementRemaining - delta);
        if (ElementRemaining <= 0) ElementAura = BattleElement.None;
        for (int i = 0; i < statuses.Count && !IsDefeated; i++)
        {
            var status = statuses[i];
            int pulses = status.Advance(delta);
            for (int n = 0; n < pulses && !IsDefeated; n++)
            {
                float amount = status.Effect == BattleEffect.Poison || status.Effect == BattleEffect.Burn
                    ? TakeDamage(status.Power, true) : Heal(status.Power);
                if (amount > 0) ticks.Add(new BattleTurnSequence.StatusTick { Target = this, Effect = status.Effect, Amount = amount });
            }
        }
        statuses.RemoveAll(s => s.Remaining <= 0);
        if (IsDefeated) { statuses.Clear(); SetElementAura(BattleElement.None, 0); }
    }
}

public sealed class BattleTurnSequence
{
    public const float BasicAttackMana = 1f;
    private const float ParryMana = 1f;

    public struct StatusTick
    {
        public BattleParticipant Target;
        public BattleEffect Effect;
        public float Amount;
    }
    public BattleParticipant Player { get; private set; }
    public IReadOnlyList<BattleParticipant> Allies => allies;
    public bool IsAlly(BattleParticipant actor) => actor != null && allies.Contains(actor);
    private readonly List<BattleParticipant> allies = new List<BattleParticipant>();
    public BattleParticipant Enemy => enemies.Find(e => !e.IsDefeated) ?? (enemies.Count > 0 ? enemies[0] : null);
    public IReadOnlyList<BattleParticipant> Enemies => enemies;
    public IReadOnlyList<BattleParticipant> Targets => targets;
    public IReadOnlyList<StatusTick> StatusTicks => statusTicks;
    public BattleEffect CurrentEffect => effect;
    public bool LastActionMissed { get; private set; }
    private BattleElementSettings elementSettings = new BattleElementSettings();
    private BattleElement commandElement;
    private readonly List<BattleElementReactionEvent> elementEvents = new List<BattleElementReactionEvent>();
    public IReadOnlyList<BattleElementReactionEvent> ElementEvents => elementEvents;
    public void ConfigureElements(BattleElementSettings settings) => elementSettings = settings ?? new BattleElementSettings();
    public void ClearStatusTicks() => statusTicks.Clear();
    public BattleParticipant CurrentActor => order.Count > 0 ? order[index] : null;
    public BattleState State { get; private set; } = BattleState.Start;
    public int CompletedTurns { get; private set; }
    public int Round { get; private set; } = 1;
    private readonly List<BattleParticipant> enemies = new List<BattleParticipant>();
    private readonly List<BattleParticipant> order = new List<BattleParticipant>();
    private readonly List<BattleParticipant> targets = new List<BattleParticipant>();
    private readonly List<StatusTick> statusTicks = new List<StatusTick>();
    private int index;
    private bool impactApplied;
    private bool timed;
    private bool basicAttack;
    private bool followUpApplied;
    private BattleEffect effect;
    private float power;
    private float statusSeconds, tickInterval, speedMultiplier, staminaDamage;

    public bool StartBattle(CharacterData player, CharacterData enemy, float? playerHealth = null, float? enemyHealth = null)
    {
        if (player == null || enemy == null) return false;
        return StartBattle(new BattleParticipant(player, playerHealth),
            new List<BattleParticipant> { new BattleParticipant(enemy, enemyHealth) });
    }

    public bool StartBattle(BattleParticipant player, IList<BattleParticipant> opponents, bool enablePartyStamina = false)
    {
        Player = null;
        allies.Clear();
        enemies.Clear();
        order.Clear();
        targets.Clear();
        statusTicks.Clear();
        index = CompletedTurns = 0;
        Round = 1;
        State = BattleState.Start;
        impactApplied = false;
        timed = false;
        if (player == null || player.Data == null || player.IsDefeated || opponents == null) return false;
        player.InitializeStamina(enablePartyStamina);
        foreach (var opponent in opponents)
            if (opponent != null && opponent.Data != null && !opponent.IsDefeated && opponent != player && !enemies.Contains(opponent))
                enemies.Add(opponent);
        if (enemies.Count == 0) return false;
        Player = player;
        allies.Add(player);
        order.Add(player);
        // Inserción estable para que el jugador gane los empates.
        foreach (var opponent in enemies)
        {
            opponent.InitializeStamina(true);
            int at = order.FindIndex(p => p.Data.speed < opponent.Data.speed);
            if (at < 0) order.Add(opponent);
            else order.Insert(at, opponent);
        }
        SetTurn();
        return true;
    }

    public bool StartTimedBattle(BattleParticipant player, IList<BattleParticipant> opponents, bool enablePartyStamina = false)
    {
        if (!StartBattle(player, opponents, enablePartyStamina)) return false;
        timed = true;
        State = BattleState.Charging;
        return true;
    }

    public bool StartTimedBattle(BattleParticipant player, IList<BattleParticipant> companions,
        IList<BattleParticipant> opponents, bool enablePartyStamina = false)
    {
        if (!StartTimedBattle(player, opponents, enablePartyStamina)) return false;
        if (companions != null)
            foreach (var ally in companions)
            {
                if (ally == null || ally.Data == null || allies.Contains(ally) || enemies.Contains(ally)) continue;
                allies.Add(ally);
                ally.InitializeStamina(enablePartyStamina);
                order.Add(ally);
            }
        return true;
    }

    // El reloj decide quién actúa; los estados avanzan independientemente de la acción.
    public bool ActivateTimedActor(BattleParticipant actor)
    {
        if (!timed || State != BattleState.Charging || actor == null || actor.IsDefeated) return false;
        int at = order.IndexOf(actor);
        if (at < 0) return false;
        index = at;
        if (CheckEnd()) return false;
        if (actor.IsStunned) return false;
        SetTurn();
        return true;
    }

    public void ReleaseTimedActor()
    {
        if (timed && State == BattleState.PlayerTurn) State = BattleState.Charging;
    }

    public bool AdvanceTime(float delta, BattleTimeGauge gauge = null)
    {
        if (!timed || State != BattleState.Charging || delta <= 0) return false;
        statusTicks.Clear();
        // Procesar los pulsos en orden temporal incluso si un fotograma abarca varios.
        float remaining = delta;
        while (remaining > 0)
        {
            float step = remaining;
            foreach (var actor in order) step = Mathf.Min(step, Mathf.Max(.0001f, actor.TimeToStatusEvent));
            gauge?.Tick(step);
            foreach (var actor in order) actor.AdvanceStatuses(step, statusTicks);
            remaining = Mathf.Max(0, remaining - step);
            if (CheckEnd()) return true;
        }
        return statusTicks.Count > 0;
    }

    private void SetTurn() => State = IsAlly(CurrentActor) ? BattleState.PlayerTurn : BattleState.EnemyTurn;

    public bool BeginAttack(BattleState side) => BeginCommand(side, null, null, null);

    public bool BeginEnvironmentAction(BattleEnvironmentObject source, BattleAbility triggerAbility = null)
    {
        if (State != BattleState.PlayerTurn || CurrentActor == null || source == null) return false;
        bool healing = source.effect == BattleEnvironmentObject.Effect.HealAllies;
        targets.Clear();
        targets.AddRange((healing ? allies : enemies).FindAll(a => !a.IsDefeated));
        if (targets.Count == 0 || (triggerAbility != null && !CurrentActor.SpendMana(triggerAbility.manaCost))) return false;
        CurrentActor.CommitAction();
        commandElement = BattleElement.None;
        LastActionMissed = false;
        elementEvents.Clear();
        basicAttack = followUpApplied = impactApplied = false;
        effect = healing ? BattleEffect.Heal : BattleEffect.Damage;
        power = Mathf.Max(1f, source.power);
        staminaDamage = healing ? 0f : Mathf.Max(0f, source.staminaDamage);
        State = BattleState.Busy;
        return true;
    }

    public bool BeginCommand(BattleState side, BattleAbility ability, BattleItem item, BattleParticipant target)
    {
        if (State != side || (side != BattleState.PlayerTurn && side != BattleState.EnemyTurn) ||
            CurrentActor == null || (ability != null && item != null)) return false;
        var actor = CurrentActor;
        var mode = ability != null ? ability.target : item != null ? item.target : BattleTargetMode.Enemy;
        var commandEffect = ability != null ? ability.effect : item != null ? item.effect : BattleEffect.Damage;
        targets.Clear();
        bool friendly = IsAlly(actor);
        var friends = friendly ? allies : enemies;
        if (mode == BattleTargetMode.Self)
        {
            if (actor.CanReceiveFriendlyEffect(commandEffect)) targets.Add(actor);
        }
        else if (mode == BattleTargetMode.Ally)
        {
            if (target != null && friends.Contains(target) && target.CanReceiveFriendlyEffect(commandEffect)) targets.Add(target);
        }
        else if (mode == BattleTargetMode.AllAllies)
            targets.AddRange(friends.FindAll(a => a.CanReceiveFriendlyEffect(commandEffect)));
        else if (mode == BattleTargetMode.AllEnemies)
        {
            if (commandEffect != BattleEffect.Revive) targets.AddRange((friendly ? enemies : allies).FindAll(e => !e.IsDefeated));
        }
        else
        {
            if (commandEffect == BattleEffect.Revive) return false;
            if (target == null) target = (friendly ? enemies : allies).Find(a => !a.IsDefeated);
            if (target != null && !target.IsDefeated &&
                (friendly ? enemies.Contains(target) : allies.Contains(target))) targets.Add(target);
        }
        if (targets.Count == 0 || (ability != null && !actor.SpendMana(ability.manaCost))) return false;
        actor.CommitAction();
        basicAttack = ability == null && item == null;
        followUpApplied = false;
        effect = ability != null ? ability.effect : item != null ? item.effect : BattleEffect.Damage;
        commandElement = ability != null && effect == BattleEffect.Damage ? ability.element : BattleElement.None;
        LastActionMissed = effect == BattleEffect.Damage && actor.AccuracyPenalty > 0 && Random.value < actor.AccuracyPenalty;
        elementEvents.Clear();
        power = ability != null ? ability.power : item != null ? item.power : -1f;
        statusSeconds = ability != null ? ability.durationSeconds : item != null ? item.durationSeconds : 0;
        tickInterval = ability != null ? ability.tickInterval : item != null ? item.tickInterval : 2;
        speedMultiplier = ability != null ? ability.speedMultiplier : item != null ? item.speedMultiplier : 1;
        staminaDamage = ability != null ? Mathf.Max(0f, ability.staminaDamage) :
            item == null ? Mathf.Max(0f, actor.Data.basicStaminaDamage) : 0f;
        impactApplied = false;
        State = BattleState.Busy;
        return true;
    }

    public float ApplyAttack()
    {
        var results = ApplyCommand();
        return results.Count > 0 ? results[0] : 0f;
    }

    // El parry bloquea el impacto y recupera mana.
    public bool ParryCommand()
    {
        if (State != BattleState.Busy || impactApplied || effect != BattleEffect.Damage ||
            CurrentActor == null || IsAlly(CurrentActor) || targets.Count != 1 || !IsAlly(targets[0])) return false;
        impactApplied = true;
        var defender = targets[0];
        defender.ConsumeGuard();
        defender.RestoreMana(ParryMana);
        defender.RestoreStamina(defender.Data.parryStaminaRestore);
        return true;
    }

    public List<float> ApplyCommand()
    {
        var results = new List<float>();
        if (State != BattleState.Busy || impactApplied) return results;
        impactApplied = true;
        elementEvents.Clear();
        foreach (var target in targets)
        {
            if (LastActionMissed || (target.IsDefeated && effect != BattleEffect.Revive)) { results.Add(0); continue; }
            float amount;
            switch (effect)
            {
                case BattleEffect.Transform: amount = 0; break;
                case BattleEffect.Guard: target.Guard(); amount = 0; break;
                case BattleEffect.Heal: amount = target.Heal(power); break;
                case BattleEffect.Revive: amount = target.Revive(power); break;
                case BattleEffect.Mana: amount = target.RestoreMana(power); break;
                case BattleEffect.Poison:
                case BattleEffect.Regeneration:
                case BattleEffect.Stun:
                case BattleEffect.Slow:
                case BattleEffect.Haste:
                case BattleEffect.Burn:
                case BattleEffect.AccuracyDown:
                    target.ApplyStatus(effect, power, statusSeconds, tickInterval, speedMultiplier);
                    amount = power;
                    break;
                default:
                    bool guarded = target.IsGuarding;
                    amount = target.TakeDamage(Mathf.Max(1f, (power < 0 ? CurrentActor.Data.attackPower : power) - target.Data.defense));
                    if (effect == BattleEffect.Damage && amount > 0f && IsAlly(CurrentActor) != IsAlly(target))
                    {
                        target.DamageStamina(staminaDamage, guarded);
                        if (commandElement != BattleElement.None) ResolveElement(target, guarded);
                    }
                    break;
            }
            results.Add(amount);
        }
        if (basicAttack && results.Count > 0 && results[0] > 0f) CurrentActor.RestoreMana(BasicAttackMana);
        return results;
    }

    private void ResolveElement(BattleParticipant target, bool guarded)
    {
        var previous = target.ElementAura;
        var rule = elementSettings.Find(previous, commandElement);
        if (rule == null)
        {
            if (!target.IsDefeated) target.SetElementAura(commandElement, elementSettings.auraSeconds);
            else target.SetElementAura(BattleElement.None, 0);
            return;
        }
        target.SetElementAura(BattleElement.None, 0);
        BattleEffect visual = BattleEffect.Damage;
        float amount = 0;
        switch (rule.kind)
        {
            case BattleReactionKind.BonusDamage:
            case BattleReactionKind.AreaDamage:
                amount = target.TakeDamage(rule.power * (guarded ? .5f : 1f), true);
                break;
            case BattleReactionKind.Burn:
            case BattleReactionKind.SpreadBurn:
                visual = BattleEffect.Burn;
                target.ApplyStatus(visual, rule.power, rule.duration, rule.interval, 1);
                break;
            case BattleReactionKind.Slow:
                visual = BattleEffect.Slow;
                target.ApplyStatus(visual, 1, rule.duration, rule.interval, rule.speedMultiplier);
                break;
            case BattleReactionKind.AccuracyDown:
                visual = BattleEffect.AccuracyDown;
                target.ApplyStatus(visual, rule.power, rule.duration, rule.interval, 1);
                break;
        }
        elementEvents.Add(new BattleElementReactionEvent { Target = target, Name = rule.displayName, Effect = visual, Amount = amount });
        if (rule.kind != BattleReactionKind.SpreadBurn && rule.kind != BattleReactionKind.AreaDamage) return;
        var group = IsAlly(target) ? allies : enemies;
        foreach (var other in group)
        {
            if (other == target || other.IsDefeated) continue;
            float secondary = 0;
            if (rule.kind == BattleReactionKind.SpreadBurn)
                other.ApplyStatus(BattleEffect.Burn, rule.power, rule.duration, rule.interval, 1);
            else secondary = other.TakeDamage(rule.power);
            elementEvents.Add(new BattleElementReactionEvent { Target = other, Name = rule.displayName, Effect = visual, Amount = secondary, Secondary = true });
        }
    }

    // El segundo golpe pertenece al mismo comando y conserva su objetivo.
    public float ApplyBasicFollowUp()
    {
        if (State != BattleState.Busy || !basicAttack || !impactApplied || LastActionMissed || followUpApplied ||
            CurrentActor == null || CurrentActor.IsDefeated || targets.Count != 1 || targets[0].IsDefeated) return 0f;
        followUpApplied = true;
        bool guarded = targets[0].IsGuarding;
        float amount = targets[0].TakeDamage(Mathf.Max(1f, CurrentActor.Data.attackPower - targets[0].Data.defense));
        if (amount > 0f)
        {
            CurrentActor.RestoreMana(BasicAttackMana);
            if (IsAlly(CurrentActor) != IsAlly(targets[0]))
                targets[0].DamageStamina(CurrentActor.Data.basicStaminaDamage, guarded);
        }
        return amount;
    }

    // La ruptura consume la próxima acción del personaje y restaura su aguante.
    public bool SkipBrokenTurn()
    {
        if ((State != BattleState.EnemyTurn && State != BattleState.PlayerTurn) || CurrentActor == null || !CurrentActor.IsBroken) return false;
        CurrentActor.RecoverFromBreak();
        CompletedTurns++;
        if (!CheckEnd()) State = BattleState.Charging;
        return true;
    }

    public bool Defend()
    {
        if (State != BattleState.PlayerTurn) return false;
        CurrentActor.CommitAction();
        CurrentActor.Guard();
        if (timed) FinishTimedTurn();
        else Advance();
        return true;
    }

    public bool FinishAttack()
    {
        if (State != BattleState.Busy || !impactApplied) return false;
        if (timed) FinishTimedTurn();
        else Advance();
        return true;
    }

    // Permite cerrar un comando que no pudo alcanzar su objetivo.
    public bool CancelCommand()
    {
        if (State != BattleState.Busy || impactApplied) return false;
        impactApplied = true;
        return true;
    }

    private void FinishTimedTurn()
    {
        CompletedTurns++;
        if (!CheckEnd()) State = BattleState.Charging;
    }

    private bool CheckEnd()
    {
        if (allies.TrueForAll(a => a.IsDefeated)) { State = BattleState.Lost; return true; }
        if (enemies.TrueForAll(e => e.IsDefeated)) { State = BattleState.Won; return true; }
        return false;
    }

    public bool CheckTerrainOutcome() => State == BattleState.Charging && CheckEnd();

    public bool BeginTerrainAction(BattleAbility ability)
    {
        if (State != BattleState.PlayerTurn || CurrentActor == null || ability == null || ability is BattleComboAbility ||
            ability.effect != BattleEffect.Damage || ability.element == BattleElement.None || !CurrentActor.SpendMana(ability.manaCost)) return false;
        CurrentActor.CommitAction();
        targets.Clear();
        elementEvents.Clear();
        commandElement = BattleElement.None;
        LastActionMissed = false;
        basicAttack = followUpApplied = impactApplied = false;
        effect = BattleEffect.Damage;
        State = BattleState.Busy;
        return true;
    }

    public bool ApplyTerrainAction()
    {
        if (State != BattleState.Busy || impactApplied || targets.Count != 0) return false;
        impactApplied = true;
        return true;
    }

    private void Advance()
    {
        statusTicks.Clear();
        CompletedTurns++;
        if (CheckEnd()) return;
        // Los estados se aplican al comenzar el turno de su portador.
        for (int n = 0; n <= order.Count; n++)
        {
            index++;
            if (index >= order.Count) { index = 0; Round++; }
            if (CurrentActor.IsDefeated) continue;
            if (CurrentActor.IsBroken)
            {
                CurrentActor.RecoverFromBreak();
                CompletedTurns++;
                continue;
            }
            CurrentActor.AdvanceStatuses(2f, statusTicks);
            if (CheckEnd()) return;
            if (CurrentActor.IsDefeated) continue;
            SetTurn();
            return;
        }
    }
}
