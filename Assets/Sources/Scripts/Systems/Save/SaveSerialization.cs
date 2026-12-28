using System;
using System.Collections.Generic;

public static class SaveSerialization
{
    public static List<SaveInt> Items(Dictionary<BattleItem, int> items, SaveCatalog catalog)
    {
        var result = new List<SaveInt>();
        if (items == null) return result;
        foreach (var pair in items)
        {
            if (pair.Value <= 0 || pair.Key == null) continue;
            string id = catalog.Id(pair.Key);
            if (id == null) throw new InvalidOperationException("Objeto de combate sin catálogo: " + pair.Key.name);
            result.Add(new SaveInt(id, pair.Value));
        }
        return result;
    }
    public static Dictionary<BattleItem, int> Items(List<SaveInt> items, SaveCatalog catalog)
    {
        var result = new Dictionary<BattleItem, int>();
        if (items != null) foreach (var entry in items)
        {
            var item = catalog.Resolve<BattleItem>(entry.key);
            if (item != null && entry.value > 0) result[item] = entry.value;
        }
        return result;
    }
    public static SaveVitals Character(BaseCharacter character, SaveCatalog catalog)
    {
        string id = catalog.Id(character.characterData);
        if (id == null) throw new InvalidOperationException("Personaje sin catálogo: " + character.name);
        return new SaveVitals { characterId = id, health = character.currentHealth, mana = character.currentMana,
            items = Items(character.BattleInventory?.Snapshot(), catalog) };
    }
    public static void Apply(BaseCharacter character, SaveVitals vitals, SaveCatalog catalog)
    {
        character.currentHealth = UnityEngine.Mathf.Clamp(vitals.health, 0, character.characterData.maxHealth);
        character.currentMana = UnityEngine.Mathf.Clamp(vitals.mana, 0, character.characterData.maxMana);
        character.BattleInventory?.Restore(Items(vitals.items, catalog));
    }
}
