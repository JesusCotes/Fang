using System.Collections.Generic;
using UnityEngine;

public sealed class BattleParticipant
{
    public CharacterData Data { get; }
    public float CurrentHealth { get; private set; }
    public float CurrentMana { get; private set; }
    public bool IsDefeated => CurrentHealth <= 0f;
    public bool IsGuarding { get; private set; }
    public int PoisonTurns { get; private set; }
    public float PoisonPower { get; private set; }

    public BattleParticipant(CharacterData data, float? startingHealth = null, float? startingMana = null)
    {
        Data = data;
        CurrentHealth = Mathf.Clamp(startingHealth ?? data.maxHealth, 0f, data.maxHealth);
        CurrentMana = Mathf.Clamp(startingMana ?? data.maxMana, 0f, data.maxMana);
    }

    public float TakeDamage(float damage, bool ignoreGuard = false)
    {
        if (!ignoreGuard && IsGuarding && damage > 0f)
        {
            damage *= .5f;
            IsGuarding = false;
        }
        float applied = Mathf.Min(CurrentHealth, Mathf.Max(0f, damage));
        CurrentHealth -= applied;
        return applied;
    }

    public float Heal(float amount)
    {
        if (IsDefeated) return 0;
        float applied = Mathf.Min(Data.maxHealth - CurrentHealth, Mathf.Max(0, amount));
        CurrentHealth += applied;
        return applied;
    }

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

    public void Guard() => IsGuarding = true;

    public void Poison(float power, int turns)
    {
        PoisonPower = Mathf.Max(0, power);
        PoisonTurns = Mathf.Max(1, turns);
    }

    public float TickPoison()
    {
        if (PoisonTurns <= 0 || IsDefeated) return 0;
        PoisonTurns--;
        return TakeDamage(PoisonPower, true);
    }
}

public sealed class BattleTurnSequence
{
    public struct StatusTick
    {
        public BattleParticipant Target;
        public float Amount;
    }
    public BattleParticipant Player { get; private set; }
    public BattleParticipant Enemy => enemies.Find(e => !e.IsDefeated) ?? (enemies.Count > 0 ? enemies[0] : null);
    public IReadOnlyList<BattleParticipant> Enemies => enemies;
    public IReadOnlyList<BattleParticipant> Targets => targets;
    public IReadOnlyList<StatusTick> StatusTicks => statusTicks;
    public BattleEffect CurrentEffect => effect;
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
    private BattleEffect effect;
    private float power;
    private int duration;

    public bool StartBattle(CharacterData player, CharacterData enemy, float? playerHealth = null, float? enemyHealth = null)
    {
        if (player == null || enemy == null) return false;
        return StartBattle(new BattleParticipant(player, playerHealth),
            new List<BattleParticipant> { new BattleParticipant(enemy, enemyHealth) });
    }

    public bool StartBattle(BattleParticipant player, IList<BattleParticipant> opponents)
    {
        Player = null;
        enemies.Clear();
        order.Clear();
        targets.Clear();
        statusTicks.Clear();
        index = CompletedTurns = 0;
        Round = 1;
        State = BattleState.Start;
        impactApplied = false;
        if (player == null || player.Data == null || player.IsDefeated || opponents == null) return false;
        foreach (var opponent in opponents)
            if (opponent != null && opponent.Data != null && !opponent.IsDefeated && opponent != player && !enemies.Contains(opponent))
                enemies.Add(opponent);
        if (enemies.Count == 0) return false;
        Player = player;
        order.Add(player);
        // Inserción estable para que el jugador gane los empates.
        foreach (var opponent in enemies)
        {
            int at = order.FindIndex(p => p.Data.speed < opponent.Data.speed);
            if (at < 0) order.Add(opponent);
            else order.Insert(at, opponent);
        }
        SetTurn();
        return true;
    }

    private void SetTurn() => State = CurrentActor == Player ? BattleState.PlayerTurn : BattleState.EnemyTurn;

    public bool BeginAttack(BattleState side) => BeginCommand(side, null, null, null);

    public bool BeginCommand(BattleState side, BattleAbility ability, BattleItem item, BattleParticipant target)
    {
        if (State != side || (side != BattleState.PlayerTurn && side != BattleState.EnemyTurn) ||
            CurrentActor == null || (ability != null && item != null)) return false;
        var actor = CurrentActor;
        var mode = ability != null ? ability.target : item != null ? BattleTargetMode.Self : BattleTargetMode.Enemy;
        targets.Clear();
        if (mode == BattleTargetMode.Self) targets.Add(actor);
        else if (mode == BattleTargetMode.AllEnemies)
        {
            if (actor == Player) targets.AddRange(enemies.FindAll(e => !e.IsDefeated));
            else if (!Player.IsDefeated) targets.Add(Player);
        }
        else
        {
            if (target == null) target = actor == Player ? Enemy : Player;
            if (target != null && !target.IsDefeated &&
                (actor == Player ? enemies.Contains(target) : target == Player)) targets.Add(target);
        }
        if (targets.Count == 0 || (ability != null && !actor.SpendMana(ability.manaCost))) return false;
        effect = ability != null ? ability.effect : item != null ? item.effect : BattleEffect.Damage;
        power = ability != null ? ability.power : item != null ? item.power : -1f;
        duration = ability != null ? ability.durationTurns : 1;
        impactApplied = false;
        State = BattleState.Busy;
        return true;
    }

    public float ApplyAttack()
    {
        var results = ApplyCommand();
        return results.Count > 0 ? results[0] : 0f;
    }

    public List<float> ApplyCommand()
    {
        var results = new List<float>();
        if (State != BattleState.Busy || impactApplied) return results;
        impactApplied = true;
        foreach (var target in targets)
        {
            float amount;
            switch (effect)
            {
                case BattleEffect.Heal: amount = target.Heal(power); break;
                case BattleEffect.Mana: amount = target.RestoreMana(power); break;
                case BattleEffect.Poison:
                    target.Poison(power, duration);
                    amount = power;
                    break;
                default:
                    amount = target.TakeDamage(Mathf.Max(1f, (power < 0 ? CurrentActor.Data.attackPower : power) - target.Data.defense));
                    break;
            }
            results.Add(amount);
        }
        return results;
    }

    public bool Defend()
    {
        if (State != BattleState.PlayerTurn) return false;
        Player.Guard();
        Advance();
        return true;
    }

    public bool FinishAttack()
    {
        if (State != BattleState.Busy || !impactApplied) return false;
        Advance();
        return true;
    }

    private bool CheckEnd()
    {
        if (Player.IsDefeated) { State = BattleState.Lost; return true; }
        if (enemies.TrueForAll(e => e.IsDefeated)) { State = BattleState.Won; return true; }
        return false;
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
            float poisonDamage = CurrentActor.TickPoison();
            if (poisonDamage > 0) statusTicks.Add(new StatusTick { Target = CurrentActor, Amount = poisonDamage });
            if (CheckEnd()) return;
            if (CurrentActor.IsDefeated) continue;
            SetTurn();
            return;
        }
    }
}
