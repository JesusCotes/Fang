using System;
using System.Collections.Generic;
using UnityEngine;

public enum BattleElement { None, Fire, Water, Air, Earth }
public enum BattleReactionKind { BonusDamage, Burn, SpreadBurn, Slow, AreaDamage, AccuracyDown }

[Serializable]
public class BattleElementReactionRule
{
    public BattleElement first, second;
    public string displayName;
    public BattleReactionKind kind;
    [Min(0)] public float power = 1;
    [Min(.1f)] public float duration = 6;
    [Min(.1f)] public float interval = 2;
    [Range(.1f, 1f)] public float speedMultiplier = .65f;

    public bool Matches(BattleElement a, BattleElement b) => a != b && a != BattleElement.None && b != BattleElement.None &&
        ((first == a && second == b) || (first == b && second == a));

    public BattleElementReactionRule() { }

    public BattleElementReactionRule(BattleElement a, BattleElement b, string name, BattleReactionKind type, float strength)
    {
        first = a; second = b; displayName = name; kind = type; power = strength;
    }
}

[Serializable]
public class BattleElementSettings
{
    [Min(.1f)] public float auraSeconds = 6;
    public List<BattleElementReactionRule> reactions = new List<BattleElementReactionRule>
    {
        new BattleElementReactionRule(BattleElement.Fire, BattleElement.Water, "Quebradizo", BattleReactionKind.BonusDamage, 2),
        new BattleElementReactionRule(BattleElement.Fire, BattleElement.Earth, "Magma", BattleReactionKind.Burn, 1),
        new BattleElementReactionRule(BattleElement.Fire, BattleElement.Air, "Fogaje", BattleReactionKind.SpreadBurn, 1),
        new BattleElementReactionRule(BattleElement.Water, BattleElement.Earth, "Barro", BattleReactionKind.Slow, 1),
        new BattleElementReactionRule(BattleElement.Water, BattleElement.Air, "Cumulonimbus", BattleReactionKind.AreaDamage, 2),
        new BattleElementReactionRule(BattleElement.Air, BattleElement.Earth, "Ventisca arenosa", BattleReactionKind.AccuracyDown, .25f)
    };

    public BattleElementReactionRule Find(BattleElement a, BattleElement b) => reactions?.Find(rule => rule != null && rule.Matches(a, b));
}

public struct BattleElementReactionEvent
{
    public BattleParticipant Target;
    public string Name;
    public BattleEffect Effect;
    public float Amount;
    public bool Secondary;
}

public static class BattleElementNames
{
    public static string Name(BattleElement element)
    {
        switch (element)
        {
            case BattleElement.Fire: return "Fuego";
            case BattleElement.Water: return "Agua";
            case BattleElement.Air: return "Aire";
            case BattleElement.Earth: return "Tierra";
            default: return "";
        }
    }
}
