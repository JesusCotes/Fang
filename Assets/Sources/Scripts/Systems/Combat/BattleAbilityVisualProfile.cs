using UnityEngine;

[CreateAssetMenu(fileName = "SpellVisuals", menuName = "RPG/Combat/Ability Visual Profile")]
public sealed class BattleAbilityVisualProfile : ScriptableObject
{
    public enum Delivery { Direct, Projectile, VerticalBeam, HorizontalBeam }

    [Header("Trayectoria")]
    public Delivery delivery;
    [Tooltip("Fracción de la preparación a partir de la cual viaja el efecto.")]
    [Range(0, .95f)] public float launchAt = .65f;
    [Tooltip("Desplazamiento desde el lanzador. X apunta al objetivo.")]
    public Vector2 castOffset = new Vector2(.65f, 1.1f);
    public Vector2 targetOffset = Vector2.up;
    [Min(0)] public float arcHeight = 1f;
    [Min(.1f)] public float beamHeight = 3.5f;
    [Min(.01f)] public float beamWidth = .12f;

    [Header("Apariencia")]
    public Color primaryColor = new Color(.62f, .3f, 1);
    public Color secondaryColor = Color.white;
    [Min(.05f)] public float effectScale = 1;
    [Range(0, 48)] public int particleCount = 12;
    [Min(.05f)] public float burstSeconds = .4f;

    [Header("Rayo umbrío")]
    public bool shadowLightning;
    [Range(0, .65f)] public float darkness = .34f;
    [Range(0, 8)] public int branches = 4;
    [Range(.04f, .35f)] public float dischargeSeconds = .16f;
    public bool UsesLightning => shadowLightning && !deliveryPrefab &&
        (delivery == Delivery.VerticalBeam || delivery == Delivery.HorizontalBeam);

    [Header("Veneno")]
    public bool poisonCloud;
    [Range(0, 1)] public float mistOpacity = .34f;
    [Min(.05f)] public float poisonPulseSeconds = .42f;
    [Min(.05f)] public float mistFadeSeconds = .55f;
    public bool UsesPoisonProjectile => poisonCloud && delivery == Delivery.Projectile && !deliveryPrefab;

    [Header("Lentitud")]
    public bool reverseClock;
    [Min(.2f)] public float clockSeconds = 1.45f;
    [Min(0)] public float reverseTurnsPerSecond = .85f;
    [Range(0, 1)] public float temporalAuraOpacity = .55f;
    [Min(.05f)] public float temporalFadeSeconds = .4f;

    [Header("Prefabs opcionales por fase")]
    [Tooltip("Sustituye el efecto genérico de carga.")]
    public GameObject castPrefab;
    [Tooltip("Viaja hasta el objetivo o aparece directamente en él.")]
    public GameObject deliveryPrefab;
    public GameObject impactPrefab;
    public GameObject persistentPrefab;
    public GameObject tickPrefab;
    public GameObject endPrefab;
}
