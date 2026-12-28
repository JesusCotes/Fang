using System.Collections.Generic;
using UnityEngine;

// Evita empujones físicos entre cuerpos de personajes. Los triggers y el escenario
// conservan sus colisiones habituales.
internal static class CharacterBodyCollisions
{
    private struct IgnoredPair
    {
        public BaseCharacter First, Second;
        public Collider2D A, B;
    }

    private static readonly List<BaseCharacter> Active = new List<BaseCharacter>();
    private static readonly List<IgnoredPair> Pairs = new List<IgnoredPair>();

    public static void Register(BaseCharacter character)
    {
        if (character == null || Active.Contains(character)) return;
        var bodies = Bodies(character);
        foreach (var other in Active)
        {
            if (other == null || !other.isActiveAndEnabled) continue;
            var otherBodies = Bodies(other);
            foreach (var a in bodies)
            foreach (var b in otherBodies)
            {
                if (a == b || Physics2D.GetIgnoreCollision(a, b)) continue;
                Physics2D.IgnoreCollision(a, b, true);
                Pairs.Add(new IgnoredPair { First = character, Second = other, A = a, B = b });
            }
        }
        Active.Add(character);
    }

    public static void Unregister(BaseCharacter character)
    {
        Active.Remove(character);
        for (int i = Pairs.Count - 1; i >= 0; i--)
        {
            var pair = Pairs[i];
            if (pair.First != character && pair.Second != character) continue;
            if (pair.A != null && pair.B != null && pair.A.isActiveAndEnabled && pair.B.isActiveAndEnabled)
                Physics2D.IgnoreCollision(pair.A, pair.B, false);
            Pairs.RemoveAt(i);
        }
    }

    // Al reactivar los colliders tras un salto, recupera las exclusiones entre personajes.
    public static void RestoreIgnoredPairs(BaseCharacter character)
    {
        foreach (var pair in Pairs)
            if ((pair.First == character || pair.Second == character) &&
                pair.A != null && pair.B != null && pair.A.isActiveAndEnabled && pair.B.isActiveAndEnabled)
                Physics2D.IgnoreCollision(pair.A, pair.B, true);
    }

    private static List<Collider2D> Bodies(BaseCharacter character)
    {
        var bodies = new List<Collider2D>();
        foreach (var collider in character.GetComponentsInChildren<Collider2D>())
            if (collider.isActiveAndEnabled && !collider.isTrigger &&
                collider.GetComponentInParent<BaseCharacter>() == character)
                bodies.Add(collider);
        return bodies;
    }
}
