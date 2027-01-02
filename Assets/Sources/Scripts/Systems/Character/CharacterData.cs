using UnityEngine;
using System.Collections.Generic;

// Asegúrate de que CharacterEnums.cs esté en tu proyecto o define los enums aquí.
// public enum CharacterType { Player, NPC }
// public enum NPCRole { Ally, Enemy, Neutral }

[CreateAssetMenu(fileName = "NewCharacterData", menuName = "RPG/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("General Info")]
    public string characterName;
    public CharacterType characterType; // Define si es un jugador o un NPC
    public NPCRole initialNPCRole; // Rol inicial si es un NPC (Aliado, Enemigo, Neutral)

    [Header("Stats")]
    public float maxHealth;
    public float attackPower;
    public float defense;
    public float speed; // Velocidad base para cálculos de turno, etc.

    [Header("Combat resources")]
    [Min(0)] public float maxMana = 10f;
    [Header("Aguante")]
    [Tooltip("Permite que este personaje pierda aguante y entre en ruptura cuando el sistema está habilitado para su grupo.")]
    public bool useStamina = true;
    [Min(0)] public float maxStamina = 3f;
    [Min(1)] public float brokenDamageMultiplier = 1.25f;
    [Min(0)] public float basicStaminaDamage = 1f;
    [Min(0)] public float guardStaminaRestore = 1f;
    [Min(0)] public float parryStaminaRestore = 1f;
    public List<BattleAbility> abilities = new List<BattleAbility>();
    public List<BattleItemStack> startingItems = new List<BattleItemStack>();
    public BattleVisualProfile battleVisuals;
    public CharacterVisualFallbacks visualFallbacks = new CharacterVisualFallbacks();
    [Min(.1f)] public float battleApproachSpeed = 3f;
    [Header("Battle jump")]
    [Min(.1f)] public float battleJumpMinDistance = 3f;
    [Min(.1f)] public float battleJumpSpeed = 5f;
    [Min(0f)] public float battleJumpHeight = .8f;

    [Header("Movement Settings")]
    public float walkSpeed = 0.75f;
    public float runSpeed = 1.5f;
    [Tooltip("Multiplicador de la animación al caminar. 1 conserva el ritmo del clip."), Min(.05f)]
    public float walkAnimationSpeed = 1f;
    [Tooltip("Multiplicador de la animación al correr. También funciona con un clip de marcha compartido."), Min(.05f)]
    public float runAnimationSpeed = 1f;
    public float characterRadius = 0.25f; // Radio para detección de colisiones (OverlapCircle, CircleCast)
    public float detectionDistance = 0.2f; // Distancia para detección de obstáculos
    public Vector2 raycastOffset; // Offset para el origen de los raycasts
    public LayerMask obstacleLayer; // Capa de obstáculos para las detecciones físicas

    [Header("AI Settings")]
    [Range(0f, 1f)] public float basicAttackChance = .35f;
    public float minWaitTime = 1f;
    public float maxWaitTime = 4f;
    public float minPatrolDistance = 5f;
    public float patrolRadius = 20f;

    [Header("Visuals")]
    public GameObject battlePrefab; // Prefab que se usará en la escena de batalla
}
