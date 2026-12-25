using UnityEngine;

public enum BattleEffect { Damage, Heal, Mana, Poison }
public enum BattleTargetMode { Enemy, AllEnemies, Self }

[CreateAssetMenu(fileName = "NewAbility", menuName = "RPG/Combat/Ability")]
public class BattleAbility : ScriptableObject
{
    public string displayName;
    [Min(0)] public int manaCost;
    public BattleEffect effect;
    public BattleTargetMode target;
    [Min(0f)] public float power = 1f;
    [Min(1)] public int durationTurns = 3;
}
