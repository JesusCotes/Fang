using System;
using System.Collections.Generic;
using UnityEngine;

public enum BattleTerrainForm { Original, Fire, Water, Air, Earth, Steam, Mud }
public enum BattleTerrainReaction { Steam, SpreadFire, Mud }

[Serializable]
public class BattleTerrainRule
{
    public BattleElement incoming, surface;
    public BattleTerrainReaction reaction;
    public BattleTerrainRule() { }
    public BattleTerrainRule(BattleElement incoming, BattleElement surface, BattleTerrainReaction reaction)
    { this.incoming = incoming; this.surface = surface; this.reaction = reaction; }
}

[Serializable]
public class BattleTerrainSettings
{
    public List<BattleTerrainRule> reactions = new List<BattleTerrainRule>
    {
        new BattleTerrainRule(BattleElement.Fire, BattleElement.Water, BattleTerrainReaction.Steam),
        new BattleTerrainRule(BattleElement.Water, BattleElement.Fire, BattleTerrainReaction.Steam),
        new BattleTerrainRule(BattleElement.Air, BattleElement.Fire, BattleTerrainReaction.SpreadFire),
        new BattleTerrainRule(BattleElement.Earth, BattleElement.Water, BattleTerrainReaction.Mud)
    };
    [Min(.1f)] public float duration = 6;
    [Min(.1f)] public float fireInterval = 1;
    [Min(0)] public float fireDamage = 1;
    [Range(0, 1)] public float steamAccuracyPenalty = .25f;
    [Range(.1f, 1)] public float mudSpeedMultiplier = .65f;
    [Min(.1f)] public float spreadRadius = 3;
}

public sealed class BattleTerrainSystem
{
    private sealed class Surface
    {
        public BattleEnvironmentObject Object;
        public BattleTerrainForm Form, After;
        public float Remaining, Pulse;
    }
    public struct DamageTick { public BattleParticipant Target; public float Amount; }
    private readonly List<Surface> surfaces = new List<Surface>();
    private readonly HashSet<BattleParticipant> modified = new HashSet<BattleParticipant>();
    private readonly List<DamageTick> ticks = new List<DamageTick>();
    private BattleTerrainSettings settings;
    public IReadOnlyList<DamageTick> DamageTicks => ticks;

    public void Begin(IEnumerable<BattleEnvironmentObject> objects, BattleTerrainSettings configuration)
    {
        End();
        settings = configuration ?? new BattleTerrainSettings();
        foreach (var obj in objects)
        {
            if (obj == null || !obj.IsElementalSurface) continue;
            var form = FromElement(obj.surfaceElement);
            surfaces.Add(new Surface { Object = obj, Form = form, After = form });
            obj.CaptureTerrainVisuals();
            obj.PresentTerrain(form);
        }
    }

    public void End()
    {
        foreach (var actor in modified) actor.ClearTerrainModifiers();
        modified.Clear();
        foreach (var surface in surfaces) if (surface.Object != null) surface.Object.RestoreTerrainVisuals();
        surfaces.Clear();
        ticks.Clear();
    }

    private static BattleTerrainForm FromElement(BattleElement element)
    {
        switch (element)
        {
            case BattleElement.Fire: return BattleTerrainForm.Fire;
            case BattleElement.Water: return BattleTerrainForm.Water;
            case BattleElement.Air: return BattleTerrainForm.Air;
            case BattleElement.Earth: return BattleTerrainForm.Earth;
            default: return BattleTerrainForm.Original;
        }
    }
    private static BattleElement ElementOf(BattleTerrainForm form)
    {
        switch (form)
        {
            case BattleTerrainForm.Fire: return BattleElement.Fire;
            case BattleTerrainForm.Water: return BattleElement.Water;
            case BattleTerrainForm.Air: return BattleElement.Air;
            case BattleTerrainForm.Earth: return BattleElement.Earth;
            default: return BattleElement.None;
        }
    }
    public BattleTerrainForm FormOf(BattleEnvironmentObject obj) => surfaces.Find(s => s.Object == obj)?.Form ?? BattleTerrainForm.Original;
    private Surface Find(BattleEnvironmentObject obj) => surfaces.Find(s => s.Object == obj);
    private BattleTerrainRule Rule(Surface surface, BattleElement incoming)
    {
        if (surface == null || settings?.reactions == null || incoming == BattleElement.None) return null;
        var element = ElementOf(surface.Form);
        return settings.reactions.Find(r => r != null && r.incoming == incoming && r.surface == element);
    }
    private bool CanIgnite(Surface source, Surface other) => other != source && other.Object != null && other.Object.isActiveAndEnabled &&
        other.Object.flammable && (other.Form == BattleTerrainForm.Earth || other.Form == BattleTerrainForm.Air) &&
        Vector2.Distance(source.Object.transform.position, other.Object.transform.position) <= Mathf.Max(0, settings.spreadRadius) + other.Object.surfaceRadius;

    public bool CanReact(BattleEnvironmentObject obj, BattleElement incoming)
    {
        var surface = Find(obj);
        if (surface == null || obj == null || !obj.isActiveAndEnabled) return false;
        var rule = Rule(surface, incoming);
        return rule != null && (rule.reaction != BattleTerrainReaction.SpreadFire || surfaces.Exists(s => CanIgnite(surface, s)));
    }

    private void Change(Surface surface, BattleTerrainForm form, BattleTerrainForm after)
    {
        surface.Form = form;
        surface.After = after;
        surface.Remaining = Mathf.Max(.1f, settings.duration);
        surface.Pulse = 0;
        if (surface.Object == null) return;
        surface.Object.PresentTerrain(form);
        try { surface.Object.onTerrainChanged?.Invoke(); } catch (Exception ex) { Debug.LogException(ex); }
    }

    public bool React(BattleEnvironmentObject obj, BattleElement incoming, out string name)
    {
        name = "";
        if (!CanReact(obj, incoming)) return false;
        var surface = Find(obj);
        var rule = Rule(surface, incoming);
        switch (rule.reaction)
        {
            case BattleTerrainReaction.Steam:
                name = "Vapor";
                Change(surface, BattleTerrainForm.Steam, surface.Form == BattleTerrainForm.Fire ? BattleTerrainForm.Earth : surface.Form);
                break;
            case BattleTerrainReaction.Mud:
                name = "Barro";
                Change(surface, BattleTerrainForm.Mud, surface.Form);
                break;
            case BattleTerrainReaction.SpreadFire:
                name = "Propagación de llamas";
                foreach (var other in surfaces) if (CanIgnite(surface, other)) Change(other, BattleTerrainForm.Fire, other.Form);
                break;
        }
        return true;
    }

    public void Advance(float delta, IEnumerable<BattleParticipant> participants, Func<BattleParticipant, Vector2?> position)
    {
        ticks.Clear();
        foreach (var actor in modified) actor.ClearTerrainModifiers();
        modified.Clear();
        if (delta <= 0 || settings == null) return;
        foreach (var surface in surfaces)
        {
            var obj = surface.Object;
            if (obj == null || !obj.isActiveAndEnabled) continue;
            float step = surface.Remaining > 0 ? Mathf.Min(delta, surface.Remaining) : delta;
            float interval = Mathf.Max(.1f, settings.fireInterval);
            int pulses = 0;
            if (surface.Form == BattleTerrainForm.Fire)
            {
                surface.Pulse += step;
                pulses = Mathf.FloorToInt(surface.Pulse / interval);
                surface.Pulse -= pulses * interval;
            }
            if (surface.Remaining > 0)
            {
                surface.Remaining -= step;
                if (surface.Remaining <= 0)
                {
                    surface.Form = surface.After;
                    surface.Pulse = 0;
                    obj.PresentTerrain(surface.Form);
                    try { obj.onTerrainChanged?.Invoke(); } catch (Exception ex) { Debug.LogException(ex); }
                }
            }
            foreach (var actor in participants)
            {
                if (actor == null || actor.IsDefeated) continue;
                var pos = position(actor);
                if (!pos.HasValue || Vector2.Distance(pos.Value, obj.transform.position) > Mathf.Max(.1f, obj.surfaceRadius)) continue;
                for (int i = 0; i < pulses && !actor.IsDefeated; i++)
                {
                    float amount = actor.TakeDamage(settings.fireDamage, true);
                    if (amount > 0) ticks.Add(new DamageTick { Target = actor, Amount = amount });
                }
                if (surface.Form == BattleTerrainForm.Fire || surface.Form == BattleTerrainForm.Mud || surface.Form == BattleTerrainForm.Steam)
                {
                    actor.ApplyTerrainModifiers(surface.Form == BattleTerrainForm.Mud ? settings.mudSpeedMultiplier : 1,
                        surface.Form == BattleTerrainForm.Steam ? settings.steamAccuracyPenalty : 0, surface.Form);
                    modified.Add(actor);
                }
            }
        }
    }
}
