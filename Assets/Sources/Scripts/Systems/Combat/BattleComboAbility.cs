using UnityEngine;

[CreateAssetMenu(fileName = "NewComboAbility", menuName = "RPG/Combat/Combo Ability")]
public class BattleComboAbility : BattleAbility
{
    [Tooltip("Personaje que participa junto al usuario de la técnica. Ambos deben conocer este mismo recurso.")]
    public CharacterData partner;
    [Min(0)] public int partnerManaCost;
    [Tooltip("Puntos que se consumen de la barra compartida del grupo.")]
    [Min(0)] public int comboCost = 3;
    [Header("Animaciones opcionales")]
    public BattleDirectionalClips initiatorClips = new BattleDirectionalClips();
    public BattleDirectionalClips partnerClips = new BattleDirectionalClips();
    [Tooltip("Efecto visual opcional que aparece en cada objetivo al aplicar la técnica.")]
    public GameObject impactPrefab;
    [Min(.1f)] public float impactLifetime = 2f;
}
