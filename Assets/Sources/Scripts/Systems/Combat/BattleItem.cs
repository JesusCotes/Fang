using UnityEngine;

[CreateAssetMenu(fileName = "NewBattleItem", menuName = "RPG/Combat/Item")]
public class BattleItem : ScriptableObject
{
    public string displayName;
    public BattleEffect effect = BattleEffect.Heal;
    [Min(0f)] public float power = 5f;
}

[System.Serializable]
public class BattleItemStack
{
    public BattleItem item;
    [Min(0)] public int count = 1;
}
