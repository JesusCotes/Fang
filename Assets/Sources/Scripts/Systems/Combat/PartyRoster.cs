using System.Collections.Generic;
using UnityEngine;

// El grupo pertenece a la sesión de juego y sobrevive a los cambios de escena.
public static class PartyRoster
{
    public const int MaxCompanions = 2;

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
    }

    private static readonly List<Member> members = new List<Member>();
    public static IReadOnlyList<Member> Members => members;
    private static bool startingGroupInitialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        members.Clear();
        startingGroupInitialized = false;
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
        return true;
    }

    public static bool Remove(BaseCharacter prefab)
    {
        return members.RemoveAll(m => m.Prefab == prefab) > 0;
    }
}
