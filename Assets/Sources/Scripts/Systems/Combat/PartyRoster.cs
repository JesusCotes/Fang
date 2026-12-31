using System.Collections.Generic;
using UnityEngine;

// El grupo pertenece a la sesión de juego y sobrevive a los cambios de escena.
public static class PartyRoster
{
    public const int MaxCompanions = 2;
    public static bool IsFull => members.Count >= MaxCompanions;
    public static bool Contains(BaseCharacter prefab) =>
        prefab != null && members.Exists(member => member.Prefab == prefab);

    public sealed class Member
    {
        public BaseCharacter Prefab { get; }
        public float Health { get; private set; }
        public float Mana { get; private set; }
        private Dictionary<BattleItem, int> inventory;

        internal Member(BaseCharacter prefab)
        {
            Prefab = prefab;
            SetVitals(prefab.characterData.maxHealth, prefab.characterData.maxMana);
            inventory = new BattleInventory(prefab.characterData.startingItems).Snapshot();
        }

        public void SaveResources(BaseCharacter character)
        {
            if (character == null) return;
            SetVitals(character.currentHealth, character.currentMana);
            if (character.BattleInventory != null) inventory = character.BattleInventory.Snapshot();
        }

        public void RestoreResources(BaseCharacter character)
        {
            if (character == null) return;
            character.currentHealth = Health;
            character.currentMana = Mana;
            if (inventory != null) character.BattleInventory?.Restore(inventory);
        }
        public void SetVitals(float health, float mana)
        {
            var data = Prefab.characterData;
            Health = Mathf.Clamp(health, 0, data.maxHealth);
            Mana = Mathf.Clamp(mana, 0, data.maxMana);
        }
        internal SaveVitals Capture(SaveCatalog catalog)
        {
            string id = catalog.Id(Prefab.gameObject);
            if (id == null) throw new System.InvalidOperationException("Aliado sin catálogo: " + Prefab.name);
            return new SaveVitals { characterId = id, health = Health, mana = Mana,
                items = SaveSerialization.Items(inventory, catalog) };
        }
        internal void Restore(SaveVitals data, SaveCatalog catalog)
        {
            SetVitals(data.health, data.mana);
            inventory = SaveSerialization.Items(data.items, catalog);
        }
    }

    private static readonly List<Member> members = new List<Member>();
    public static IReadOnlyList<Member> Members => members;
    public static event System.Action Changed;
    private static bool startingGroupInitialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        members.Clear();
        startingGroupInitialized = false;
        Changed = null;
    }
    public static void Capture(SaveGameData data, SaveCatalog catalog)
    {
        PartyWorld.Current?.PrepareForSceneChange();
        foreach (var member in members) data.companions.Add(member.Capture(catalog));
    }
    public static void Restore(SaveGameData data, SaveCatalog catalog)
    {
        members.Clear();
        startingGroupInitialized = true;
        if (data.companions != null) foreach (var entry in data.companions)
        {
            var go = catalog.Resolve<GameObject>(entry.characterId);
            var prefab = go != null ? go.GetComponent<BaseCharacter>() : null;
            if (prefab == null || prefab.characterData == null || members.Count >= MaxCompanions) continue;
            var member = new Member(prefab);
            member.Restore(entry, catalog);
            members.Add(member);
        }
        Changed?.Invoke();
    }

    public static void InitializeStarting(IEnumerable<BaseCharacter> prefabs)
    {
        if (startingGroupInitialized) return;
        startingGroupInitialized = true;
        if (prefabs == null) return;
        foreach (var prefab in prefabs) Recruit(prefab);
    }
    public static bool Recruit(BaseCharacter prefab)
    {
        if (prefab == null || prefab.gameObject.scene.IsValid() || prefab.characterData == null ||
            prefab.characterData.characterType != CharacterType.NPC ||
            prefab.characterData.initialNPCRole != NPCRole.Ally || members.Count >= MaxCompanions ||
            members.Exists(m => m.Prefab == prefab)) return false;
        members.Add(new Member(prefab));
        if (Application.isPlaying) PartyWorld.Ensure();
        Changed?.Invoke();
        return true;
    }

    public static bool Remove(BaseCharacter prefab)
    {
        bool removed = members.RemoveAll(m => m.Prefab == prefab) > 0;
        if (removed) Changed?.Invoke();
        return removed;
    }
}
