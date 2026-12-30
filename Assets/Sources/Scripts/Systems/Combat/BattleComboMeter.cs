using UnityEngine;

// Recurso compartido por el grupo durante un encuentro.
public sealed class BattleComboMeter
{
    public int Points { get; private set; }
    public int Capacity { get; private set; } = 5;

    public void Reset(int capacity, int initial)
    {
        Capacity = Mathf.Max(1, capacity);
        Points = Mathf.Clamp(initial, 0, Capacity);
    }

    public int Add(int amount)
    {
        int before = Points;
        Points += Mathf.Min(Capacity - Points, Mathf.Max(0, amount));
        return Points - before;
    }

    public bool CanSpend(int amount) => amount >= 0 && Points >= amount;

    public bool Spend(int amount)
    {
        if (!CanSpend(amount)) return false;
        Points -= amount;
        return true;
    }
}
