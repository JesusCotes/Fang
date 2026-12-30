using UnityEngine;

[CreateAssetMenu(fileName = "NewBattleItem", menuName = "RPG/Combat/Item")]
public class BattleItem : ScriptableObject
{
    public string displayName;
    public BattleEffect effect = BattleEffect.Heal;
    [Tooltip("Destinatario del objeto. Los objetos del grupo pueden usarse sobre un aliado.")]
    public BattleTargetMode target = BattleTargetMode.Ally;
    [Min(0f)] public float power = 5f;
    [Min(.1f)] public float durationSeconds = 6f;
    [Min(.1f)] public float tickInterval = 2f;
    [Min(.1f)] public float speedMultiplier = 1f;
}

[System.Serializable]
public class BattleItemStack
{
    public BattleItem item;
    [Min(0)] public int count = 1;
}
