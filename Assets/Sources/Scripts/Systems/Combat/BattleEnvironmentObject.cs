using UnityEngine;
using UnityEngine.Events;

// Elemento del escenario que se puede activar durante un encuentro cercano.
public class BattleEnvironmentObject : MonoBehaviour
{
    public enum Effect { DamageEnemies, HealAllies }

    public string displayName = "Elemento del entorno";
    [Tooltip("Distancia al centro inicial del encuentro para ofrecer la acción.")]
    [Min(0)] public float encounterRadius = 5f;
    public Effect effect = Effect.DamageEnemies;
    [Min(1)] public float power = 4f;
    [Min(0)] public float staminaDamage = 1f;
    public bool oncePerBattle = true;
    [Header("Objetivo de ataques")]
    public bool allowDirectTarget = true;
    [Tooltip("Opcional. Si se asigna, solo esta habilidad puede activar el elemento al golpearlo.")]
    public BattleAbility requiredAbility;
    [Tooltip("Se ejecuta al impactar. Úsalo para animaciones o cambios del escenario.")]
    public UnityEvent onActivated = new UnityEvent();

    public bool IsInRange(Vector2 encounterCenter) => isActiveAndEnabled &&
        Vector2.Distance(transform.position, encounterCenter) <= Mathf.Max(0, encounterRadius);

    public bool CanTarget(BattleAbility ability) => allowDirectTarget &&
        (requiredAbility == null || requiredAbility == ability) &&
        (ability == null || (ability.effect == BattleEffect.Damage && ability.target == BattleTargetMode.Enemy));

    private SpriteRenderer[] highlightedSprites;
    private Color[] originalColors;

    public void SetTargetHighlighted(bool highlighted)
    {
        if (highlighted && highlightedSprites == null)
        {
            highlightedSprites = GetComponentsInChildren<SpriteRenderer>();
            originalColors = new Color[highlightedSprites.Length];
            for (int i = 0; i < highlightedSprites.Length; i++)
            {
                originalColors[i] = highlightedSprites[i].color;
                highlightedSprites[i].color = new Color(1f, .85f, .35f, originalColors[i].a);
            }
        }
        else if (!highlighted && highlightedSprites != null)
        {
            for (int i = 0; i < highlightedSprites.Length; i++)
                if (highlightedSprites[i] != null) highlightedSprites[i].color = originalColors[i];
            highlightedSprites = null;
            originalColors = null;
        }
    }

    private void OnDisable() => SetTargetHighlighted(false);

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, .65f, .2f, .6f);
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(0, encounterRadius));
    }
}
