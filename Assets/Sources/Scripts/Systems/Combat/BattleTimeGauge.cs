using System.Collections.Generic;
using UnityEngine;

// Reloj de combate. Una barra llena queda lista hasta que su dueño actúa.
public sealed class BattleTimeGauge
{
    private readonly List<BattleParticipant> participants = new List<BattleParticipant>();
    private readonly List<BattleParticipant> ready = new List<BattleParticipant>();
    private readonly Dictionary<BattleParticipant, float> charge = new Dictionary<BattleParticipant, float>();
    private readonly List<(BattleParticipant actor, float time, int order)> crossings = new List<(BattleParticipant, float, int)>();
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

    public void Initialize(IReadOnlyList<BattleParticipant> allies, IReadOnlyList<BattleParticipant> enemies,
        float seconds, float speed)
    {
        Clear();
        fillSeconds = Mathf.Max(.1f, seconds);
        referenceSpeed = Mathf.Max(1, speed);
        if (allies != null) foreach (var ally in allies) Add(ally);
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
        crossings.Clear();
        for (int i = 0; i < participants.Count; i++)
        {
            var actor = participants[i];
            if (actor.IsDefeated || actor.IsStunned) continue;
            float rate = Mathf.Max(1, actor.Data.speed) / referenceSpeed * actor.ChargeMultiplier / fillSeconds;
            float previous = charge[actor];
            float value = Mathf.Min(1, previous + delta * rate);
            charge[actor] = value;
            if (value >= 1 && !ready.Contains(actor)) crossings.Add((actor, (1 - previous) / rate, i));
        }
        crossings.Sort((a, b) => { int time = a.time.CompareTo(b.time); return time != 0 ? time : a.order.CompareTo(b.order); });
        foreach (var crossing in crossings) ready.Add(crossing.actor);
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

    public BattleParticipant NextReady(System.Predicate<BattleParticipant> matches)
    {
        foreach (var actor in ready)
            if (!actor.IsDefeated && !actor.IsStunned && matches(actor)) return actor;
        return null;
    }

    public bool Consume(BattleParticipant actor)
    {
        if (!IsReady(actor)) return false;
        ready.Remove(actor);
        charge[actor] = 0;
        return true;
    }

    public void ResetAfterRevive(BattleParticipant actor)
    {
        if (actor == null || !charge.ContainsKey(actor)) return;
        charge[actor] = 0;
        ready.Remove(actor);
    }

    public void RefundReady(BattleParticipant actor)
    {
        if (actor == null || actor.IsDefeated || !charge.ContainsKey(actor) || ready.Contains(actor)) return;
        charge[actor] = 1f;
        ready.Add(actor);
    }

    public void Clear()
    {
        participants.Clear();
        ready.Clear();
        charge.Clear();
    }
}
