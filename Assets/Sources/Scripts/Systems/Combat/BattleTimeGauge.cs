using System.Collections.Generic;
using UnityEngine;

// Reloj de combate. Una barra llena queda lista hasta que su dueño actúa.
public sealed class BattleTimeGauge
{
    private readonly List<BattleParticipant> participants = new List<BattleParticipant>();
    private readonly List<BattleParticipant> ready = new List<BattleParticipant>();
    private readonly Dictionary<BattleParticipant, float> charge = new Dictionary<BattleParticipant, float>();
    private float fillSeconds, referenceSpeed;

    public IReadOnlyList<BattleParticipant> Participants => participants;

    public void Initialize(BattleParticipant player, IReadOnlyList<BattleParticipant> enemies, float seconds, float speed)
    {
        participants.Clear();
        ready.Clear();
        charge.Clear();
        fillSeconds = Mathf.Max(.1f, seconds);
        referenceSpeed = Mathf.Max(1, speed);
        Add(player);
        if (enemies != null) foreach (var enemy in enemies) Add(enemy);
    }

    private void Add(BattleParticipant actor)
    {
        if (actor == null || charge.ContainsKey(actor)) return;
        participants.Add(actor);
        charge.Add(actor, 0);
    }

    public void Tick(float delta)
    {
        if (delta <= 0) return;
        foreach (var actor in participants)
        {
            if (actor.IsDefeated || actor.IsStunned) continue;
            float value = Mathf.Min(1, charge[actor] + delta / fillSeconds *
                Mathf.Max(1, actor.Data.speed) / referenceSpeed * actor.ChargeMultiplier);
            charge[actor] = value;
            if (value >= 1 && !ready.Contains(actor)) ready.Add(actor);
        }
        ready.RemoveAll(actor => actor.IsDefeated);
    }

    public float Progress(BattleParticipant actor) =>
        actor != null && charge.TryGetValue(actor, out float value) ? value : 0;

    public bool IsReady(BattleParticipant actor) =>
        actor != null && !actor.IsDefeated && !actor.IsStunned && ready.Contains(actor);

    public BattleParticipant NextEnemy(BattleParticipant player)
    {
        foreach (var actor in ready)
            if (actor != player && !actor.IsDefeated && !actor.IsStunned) return actor;
        return null;
    }

    public bool Consume(BattleParticipant actor)
    {
        if (!IsReady(actor)) return false;
        ready.Remove(actor);
        charge[actor] = 0;
        return true;
    }

    public void Clear()
    {
        participants.Clear();
        ready.Clear();
        charge.Clear();
    }
}
