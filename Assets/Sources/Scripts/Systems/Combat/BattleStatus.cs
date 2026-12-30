using UnityEngine;

// Duración y pulsos medidos en segundos del reloj de combate.
public sealed class BattleStatus
{
    public BattleEffect Effect { get; }
    public float Remaining { get; private set; }
    public float Power { get; private set; }
    public float SpeedMultiplier { get; private set; }
    private float interval;
    private float untilPulse;
    public float TimeToEvent => IsPeriodic
        ? Mathf.Min(Remaining, untilPulse) : Remaining;
    private bool IsPeriodic => Effect == BattleEffect.Poison || Effect == BattleEffect.Regeneration || Effect == BattleEffect.Burn;

    public BattleStatus(BattleEffect effect, float power, float seconds, float tickInterval, float multiplier)
    {
        Effect = effect;
        Refresh(power, seconds, tickInterval, multiplier);
    }

    public void Refresh(float power, float seconds, float tickInterval, float multiplier)
    {
        Power = Mathf.Max(0, power);
        Remaining = Mathf.Max(.1f, seconds);
        interval = Mathf.Min(Remaining, Mathf.Max(.1f, tickInterval));
        untilPulse = untilPulse > 0 ? Mathf.Min(untilPulse, interval) : interval;
        SpeedMultiplier = Mathf.Clamp(multiplier, .1f, 3f);
    }

    // Devuelve todos los pulsos vencidos, incluido el del instante de expiración.
    public int Advance(float delta)
    {
        float step = Mathf.Min(Mathf.Max(0, delta), Remaining);
        Remaining = Mathf.Max(0, Remaining - step);
        if (!IsPeriodic) return 0;
        untilPulse -= step;
        int count = 0;
        while (untilPulse <= .0001f)
        {
            count++;
            untilPulse += interval;
        }
        return count;
    }
}

public static class BattleStatusRules
{
    public static bool IsStatus(BattleEffect effect) =>
        effect == BattleEffect.Poison || effect == BattleEffect.Regeneration || effect == BattleEffect.Stun ||
        effect == BattleEffect.Slow || effect == BattleEffect.Haste || effect == BattleEffect.Burn || effect == BattleEffect.AccuracyDown;

    public static string Name(BattleEffect effect)
    {
        switch (effect)
        {
            case BattleEffect.Poison: return "Veneno";
            case BattleEffect.Regeneration: return "Regeneración";
            case BattleEffect.Stun: return "Aturdimiento";
            case BattleEffect.Slow: return "Lentitud";
            case BattleEffect.Haste: return "Prisa";
            case BattleEffect.Burn: return "Quemadura";
            case BattleEffect.AccuracyDown: return "Precisión reducida";
            default: return "";
        }
    }

    public static Color ColorFor(BattleEffect effect)
    {
        switch (effect)
        {
            case BattleEffect.Heal:
            case BattleEffect.Revive:
            case BattleEffect.Regeneration: return new Color(.3f, 1f, .55f);
            case BattleEffect.Mana: return new Color(.35f, .7f, 1f);
            case BattleEffect.Poison: return new Color(.75f, .38f, 1f);
            case BattleEffect.Burn: return new Color(1f, .36f, .12f);
            case BattleEffect.AccuracyDown: return new Color(.76f, .66f, .45f);
            case BattleEffect.Stun: return new Color(1f, .86f, .3f);
            case BattleEffect.Slow: return new Color(.35f, .65f, 1f);
            case BattleEffect.Haste: return new Color(.3f, 1f, .85f);
            default: return new Color(1f, .7f, .3f);
        }
    }
}
