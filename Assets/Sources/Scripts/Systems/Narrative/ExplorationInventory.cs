using System.Collections.Generic;
using UnityEngine;

// Objetos del grupo durante la sesión. Los consumibles de combate conservan su inventario actual.
public static class ExplorationInventory
{
    private static readonly Dictionary<WorldItemDefinition, int> items = new Dictionary<WorldItemDefinition, int>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetSession() => items.Clear();
    public static void Capture(SaveGameData data, SaveCatalog catalog)
    {
        foreach (var pair in items)
        {
            string id = catalog.Id(pair.Key);
            if (id == null) throw new System.InvalidOperationException("Objeto sin catálogo: " + pair.Key.name);
            data.explorationItems.Add(new SaveInt(id, pair.Value));
        }
    }
    public static void Restore(SaveGameData data, SaveCatalog catalog)
    {
        items.Clear();
        if (data.explorationItems == null) return;
        foreach (var entry in data.explorationItems)
        {
            var item = catalog.Resolve<WorldItemDefinition>(entry.key);
            if (item != null && entry.value > 0) items[item] = entry.value;
        }
    }
    public static int Count(string id)
    {
        int count = 0;
        foreach (var pair in items)
            if (pair.Key != null && pair.Key.itemId == id) count += pair.Value;
        return count;
    }
    public static IEnumerable<KeyValuePair<WorldItemDefinition, int>> Items => items;
    public static void Add(WorldItemDefinition item, int amount = 1)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.itemId) || amount <= 0) return;
        items.TryGetValue(item, out int count);
        items[item] = count + amount;
        QuestJournal.Report(QuestObjectiveType.Collect, item.itemId);
    }
    public static bool Remove(string id)
    {
        WorldItemDefinition found = null;
        foreach (var pair in items)
            if (pair.Key != null && pair.Key.itemId == id && pair.Value > 0) { found = pair.Key; break; }
        if (found == null) return false;
        if (--items[found] == 0) items.Remove(found);
        return true;
    }
}
