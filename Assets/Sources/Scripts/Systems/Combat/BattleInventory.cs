using System.Collections.Generic;

// Inventario de la instancia del personaje. Los assets de configuración permanecen intactos.
public sealed class BattleInventory
{
    private Dictionary<BattleItem, int> counts = new Dictionary<BattleItem, int>();

    public BattleInventory(IEnumerable<BattleItemStack> initial)
    {
        if (initial == null) return;
        foreach (var stack in initial)
            if (stack != null && stack.item != null && stack.count > 0)
                counts[stack.item] = Count(stack.item) + stack.count;
    }

    public int Count(BattleItem item) => item != null && counts.TryGetValue(item, out int count) ? count : 0;
    public bool Consume(BattleItem item)
    {
        if (Count(item) <= 0) return false;
        counts[item]--;
        return true;
    }

    public Dictionary<BattleItem, int> Snapshot() => new Dictionary<BattleItem, int>(counts);
    public void Restore(Dictionary<BattleItem, int> snapshot) => counts = new Dictionary<BattleItem, int>(snapshot);
}
