using UnityEngine;
using UnityEngine.Events;

// Elemento del escenario que se puede activar durante un encuentro cercano.
public class BattleEnvironmentObject : MonoBehaviour
{
    public enum Effect { DamageEnemies, HealAllies }

    public string displayName = "Elemento del entorno";
    [Tooltip("Distancia al centro inicial del encuentro para permitir seleccionarlo como objetivo.")]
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

    [Header("Superficie elemental opcional")]
    [Tooltip("None conserva la activación habitual del objeto.")]
    public BattleElement surfaceElement;
    [Min(.1f)] public float surfaceRadius = 1.5f;
    [Tooltip("Permite que el fuego se propague a esta superficie.")]
    public bool flammable;
    public GameObject baseVisual, fireVisual, steamVisual, mudVisual;
    public UnityEvent onTerrainChanged = new UnityEvent();
    public bool IsElementalSurface => surfaceElement != BattleElement.None;

    private bool visualsCaptured, baseWasActive, fireWasActive, steamWasActive, mudWasActive;
    public void CaptureTerrainVisuals()
    {
        if (visualsCaptured) return;
        visualsCaptured = true;
        baseWasActive = baseVisual != null && baseVisual.activeSelf;
        fireWasActive = fireVisual != null && fireVisual.activeSelf;
        steamWasActive = steamVisual != null && steamVisual.activeSelf;
        mudWasActive = mudVisual != null && mudVisual.activeSelf;
        PresentTerrain(BattleTerrainForm.Original);
    }
    private void SetVisual(GameObject visual, bool active)
    {
        if (visual != null && visual != gameObject && !transform.IsChildOf(visual.transform)) visual.SetActive(active);
    }
    public void PresentTerrain(BattleTerrainForm form)
    {
        bool showBase = (surfaceElement == BattleElement.Water && form == BattleTerrainForm.Water) ||
            (surfaceElement == BattleElement.Earth && form == BattleTerrainForm.Earth) ||
            (surfaceElement == BattleElement.Air && form == BattleTerrainForm.Air);
        SetVisual(baseVisual, showBase || form == BattleTerrainForm.Original);
        SetVisual(fireVisual, form == BattleTerrainForm.Fire);
        SetVisual(steamVisual, form == BattleTerrainForm.Steam);
        SetVisual(mudVisual, form == BattleTerrainForm.Mud);
    }
    public void RestoreTerrainVisuals()
    {
        if (!visualsCaptured) return;
        SetVisual(baseVisual, baseWasActive);
        SetVisual(fireVisual, fireWasActive);
        SetVisual(steamVisual, steamWasActive);
        SetVisual(mudVisual, mudWasActive);
        visualsCaptured = false;
    }

    public bool IsInRange(Vector2 encounterCenter) => isActiveAndEnabled &&
        Vector2.Distance(transform.position, encounterCenter) <= Mathf.Max(0, encounterRadius) + (IsElementalSurface ? surfaceRadius : 0);

    public bool CanTarget(BattleAbility ability) => allowDirectTarget &&
        (requiredAbility == null || requiredAbility == ability) &&
        (IsElementalSurface ? ability != null && !(ability is BattleComboAbility) && ability.element != BattleElement.None &&
            ability.effect == BattleEffect.Damage && ability.target == BattleTargetMode.Enemy :
        (ability == null || (ability.effect == BattleEffect.Damage && ability.target == BattleTargetMode.Enemy)));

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
        if (IsElementalSurface)
        {
            Gizmos.color = new Color(.2f, .8f, 1f, .65f);
            Gizmos.DrawWireSphere(transform.position, Mathf.Max(.1f, surfaceRadius));
        }
    }
}
