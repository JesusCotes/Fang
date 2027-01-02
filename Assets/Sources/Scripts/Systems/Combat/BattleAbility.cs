using UnityEngine;

public enum BattleEffect { Damage, Heal, Mana, Poison, Regeneration, Stun, Slow, Haste, Revive, Burn, AccuracyDown, Guard, Transform }
public enum BattleHitReaction { Standard, Electric }
public enum BattleTargetMode { Enemy, AllEnemies, Self, Ally, AllAllies }
public enum BattleActionRange { Ranged, Melee }

[CreateAssetMenu(fileName = "NewAbility", menuName = "RPG/Combat/Ability")]
public class BattleAbility : ScriptableObject
{
    public string displayName;
    [Tooltip("Perfil opcional compartido. Sin perfil se conservan los efectos generales.")]
    public BattleAbilityVisualProfile visualProfile;
    [Min(0)] public int manaCost;
    public BattleEffect effect;
    [Tooltip("Elemento aplicado al impactar con una habilidad de daño. None conserva el comportamiento normal.")]
    public BattleElement element;
    [Tooltip("Reacción visual al causar daño. Se puede cambiar por habilidad.")]
    public BattleHitReaction hitReaction = BattleHitReaction.Standard;
    public BattleTargetMode target;
    [Tooltip("Cuerpo a cuerpo acerca al personaje a su objetivo antes de ejecutar la habilidad.")]
    public BattleActionRange range = BattleActionRange.Ranged;
    [Min(0f)] public float power = 1f;
    [Tooltip("Aguante que reduce al causar daño a un enemigo. Cero no reduce aguante.")]
    [Min(0f)] public float staminaDamage;
    [HideInInspector, Min(1)] public int durationTurns = 3;
    [Min(.1f)] public float durationSeconds = 6f;
    [Min(.1f)] public float tickInterval = 2f;
    [Min(.1f)] public float speedMultiplier = 1f;
}
