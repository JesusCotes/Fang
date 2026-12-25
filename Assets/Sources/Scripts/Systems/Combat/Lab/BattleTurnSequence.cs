using UnityEngine;

// La salud de la batalla se conserva en memoria sin modificar CharacterData.
public sealed class BattleParticipant
{
    public CharacterData Data { get; }
    public float CurrentHealth { get; private set; }
    public bool IsDefeated => CurrentHealth <= 0f;
    public bool IsGuarding { get; private set; }

    public BattleParticipant(CharacterData data)
    {
        Data = data;
        CurrentHealth = data.maxHealth;
    }

    public float TakeDamage(float damage)
    {
        if (IsGuarding && damage > 0f)
        {
            damage *= 0.5f;
            IsGuarding = false;
        }
        float applied = Mathf.Min(CurrentHealth, Mathf.Max(0f, damage));
        CurrentHealth -= applied;
        return applied;
    }

    public void Guard() => IsGuarding = true;
}

public sealed class BattleTurnSequence
{
    public BattleParticipant Player { get; private set; }
    public BattleParticipant Enemy { get; private set; }
    public BattleState State { get; private set; } = BattleState.Start;
    public int CompletedTurns { get; private set; }
    public int Round => CompletedTurns / 2 + 1;
    private BattleState attackingSide;
    private bool impactApplied;

    public bool StartBattle(CharacterData player, CharacterData enemy)
    {
        Player = null;
        Enemy = null;
        CompletedTurns = 0;
        State = BattleState.Start;
        impactApplied = false;
        if (player == null || enemy == null || player.maxHealth <= 0 || enemy.maxHealth <= 0)
            return false;

        Player = new BattleParticipant(player);
        Enemy = new BattleParticipant(enemy);
        // En caso de empate empieza el jugador.
        State = player.speed >= enemy.speed ? BattleState.PlayerTurn : BattleState.EnemyTurn;
        return true;
    }

    public bool BeginAttack(BattleState side)
    {
        if (State != side || (side != BattleState.PlayerTurn && side != BattleState.EnemyTurn))
            return false;

        attackingSide = side;
        impactApplied = false;
        State = BattleState.Busy;
        return true;
    }

    public bool Defend()
    {
        if (State != BattleState.PlayerTurn) return false;
        Player.Guard();
        CompletedTurns++;
        State = BattleState.EnemyTurn;
        return true;
    }

    public float ApplyAttack()
    {
        if (State != BattleState.Busy || impactApplied) return 0f;
        impactApplied = true;
        BattleParticipant attacker = attackingSide == BattleState.PlayerTurn ? Player : Enemy;
        BattleParticipant target = attackingSide == BattleState.PlayerTurn ? Enemy : Player;
        float damage = Mathf.Max(1f, attacker.Data.attackPower - target.Data.defense);
        return target.TakeDamage(damage);
    }

    public bool FinishAttack()
    {
        if (State != BattleState.Busy || !impactApplied) return false;
        CompletedTurns++;
        if (Enemy.IsDefeated) State = BattleState.Won;
        else if (Player.IsDefeated) State = BattleState.Lost;
        else State = attackingSide == BattleState.PlayerTurn ? BattleState.EnemyTurn : BattleState.PlayerTurn;
        return true;
    }
}
