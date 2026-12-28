using UnityEngine;

public enum BattleEffect { Damage, Heal, Mana, Poison, Regeneration, Stun, Slow, Haste }
public enum BattleTargetMode { Enemy, AllEnemies, Self, Ally, AllAllies }
public enum BattleActionRange { Ranged, Melee }

[CreateAssetMenu(fileName = "NewAbility", menuName = "RPG/Combat/Ability")]
public class BattleAbility : ScriptableObject
{
    public string displayName;
    [Min(0)] public int manaCost;
    public BattleEffect effect;
    public BattleTargetMode target;
    [Tooltip("Cuerpo a cuerpo acerca al personaje a su objetivo antes de ejecutar la habilidad.")]
    public BattleActionRange range = BattleActionRange.Ranged;
    [Min(0f)] public float power = 1f;
    [HideInInspector, Min(1)] public int durationTurns = 3;
    [Min(.1f)] public float durationSeconds = 6f;
    [Min(.1f)] public float tickInterval = 2f;
    [Min(.1f)] public float speedMultiplier = 1f;
}
