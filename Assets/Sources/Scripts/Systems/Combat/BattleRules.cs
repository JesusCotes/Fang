using UnityEngine;

// Reglas compartidas por todos los encuentros y escenas.
[CreateAssetMenu(fileName = "BattleRules", menuName = "RPG/Combat/Global Battle Rules")]
public sealed class BattleRules : ScriptableObject
{
    public const string ResourcePath = "Combat/BattleRules";

    public LayerMask obstacleLayer;
    [Min(.01f)] public float characterRadius = .3f;
    [Min(0)] public float battleSpacing = 3;
    public bool enablePartyStamina;
    public bool showEnemyCombatantUI;
    [Tooltip("Muestra la ficha compacta de inspección en la esquina superior derecha.")]
    public bool showEnemyInspection = true;
    public bool showEnemyStamina = true;
    public BattleImpactSettings impactSettings = new BattleImpactSettings();
    [Header("Active Time Battle")]
    [Min(.1f)] public float atbFillSeconds = 4;
    [Min(1)] public float atbReferenceSpeed = 3;
    public bool waitWhileSelecting;
    [Header("Parry")]
    public bool enableParry = true;
    [Min(.25f)] public float parryWindupSeconds = .65f;
    [Min(.05f)] public float parryWindowSeconds = .2f;
    public BattleParryVisualSettings parryVisual = new BattleParryVisualSettings();
    public bool enableTimedBasicHits = true;
    [Min(.05f)] public float timedHitWindowSeconds = .18f;
    [Header("Combo compartido")]
    [Min(1)] public int comboCapacity = 5;
    [Min(0)] public int initialComboPoints;
    [Min(0)] public int basicComboGain = 1, abilityComboGain = 1, parryComboGain = 1, doubleHitComboBonus = 1;
    [Header("Reacciones")]
    public BattleElementSettings elementSettings = new BattleElementSettings();
    public BattleTerrainSettings terrainSettings = new BattleTerrainSettings();
}

// Al iniciar desde un mapa sin gestores, crea el mismo servicio persistente que usa Entrance.
public static class BattleRuntimeBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureManagers()
    {
        var game = GameManager.Instance;
        var battle = BattleManager.Instance;
        if (game != null && battle != null) return;
        var host = game != null ? game.gameObject : battle != null ? battle.gameObject : new GameObject("GameManager");
        if (game == null) host.AddComponent<GameManager>();
        if (battle == null) host.AddComponent<BattleManager>();
    }
}
