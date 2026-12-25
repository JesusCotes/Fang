using System;
using System.Collections;
using UnityEngine;

// Presentación visual de prueba. Los cuerpos físicos permanecen en sus posiciones.
public class BattleLabAttackMotion : MonoBehaviour
{
    [SerializeField] private SpriteRenderer playerRenderer;
    [SerializeField] private SpriteRenderer enemyRenderer;
    [SerializeField] private CircleCollider2D playerCollider;
    [SerializeField] private CircleCollider2D enemyCollider;
    [SerializeField] private Sprite effectSprite;

    private SpriteRenderer playerVisual;
    private SpriteRenderer enemyVisual;
    private SpriteRenderer slash;

    private void Awake()
    {
        playerVisual = CreateVisual(playerRenderer);
        enemyVisual = CreateVisual(enemyRenderer);
        var effect = new GameObject("Attack effect", typeof(SpriteRenderer));
        slash = effect.GetComponent<SpriteRenderer>();
        slash.sprite = effectSprite;
        slash.sortingOrder = 20;
        slash.enabled = false;
    }

    private static SpriteRenderer CreateVisual(SpriteRenderer source)
    {
        var child = new GameObject("Combat visual", typeof(SpriteRenderer));
        child.transform.SetParent(source.transform, false);
        var visual = child.GetComponent<SpriteRenderer>();
        visual.sprite = source.sprite;
        visual.color = source.color;
        visual.sortingLayerID = source.sortingLayerID;
        visual.sortingOrder = source.sortingOrder;
        visual.flipX = source.flipX;
        visual.flipY = source.flipY;
        source.enabled = false;
        return visual;
    }

    public IEnumerator Play(bool playerAttacks, Action impact)
    {
        SpriteRenderer attacker = playerAttacks ? playerVisual : enemyVisual;
        SpriteRenderer target = playerAttacks ? enemyVisual : playerVisual;
        CircleCollider2D body = playerAttacks ? playerCollider : enemyCollider;
        Vector2 direction = ((Vector2)target.transform.position - (Vector2)attacker.transform.position).normalized;
        float distance = Mathf.Min(0.7f, Mathf.Max(0f,
            Vector2.Distance(attacker.transform.position, target.transform.position) - 0.8f));
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(body.bounds.center, body.radius, direction, distance))
        {
            if (hit.collider == playerCollider || hit.collider == enemyCollider || hit.collider.isTrigger) continue;
            distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - 0.05f));
        }

        Vector3 offset = (Vector3)(direction * distance);
        Color targetColor = target.color;
        float elapsed = 0f;
        const float travelTime = 0.2f;
        while (elapsed < travelTime)
        {
            elapsed += Time.deltaTime;
            attacker.transform.position = attacker.transform.parent.position + offset * Mathf.Clamp01(elapsed / travelTime);
            yield return null;
        }

        impact();
        slash.transform.position = target.transform.position;
        slash.transform.rotation = Quaternion.Euler(0f, 0f, -35f);
        slash.enabled = true;
        elapsed = 0f;
        const float returnTime = 0.3f;
        while (elapsed < returnTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / returnTime);
            attacker.transform.position = attacker.transform.parent.position + offset * (1f - t);
            target.color = Color.Lerp(new Color(1f, 0.35f, 0.25f), targetColor, t);
            if (effectSprite != null)
                slash.transform.localScale = new Vector3((0.5f + t * 0.5f) / effectSprite.bounds.size.x,
                    0.08f / effectSprite.bounds.size.y, 1f);
            slash.color = new Color(1f, 0.82f, 0.4f, 1f - t);
            yield return null;
        }
        ResetPose();
    }

    public void ResetPose()
    {
        if (playerVisual != null)
        {
            playerVisual.transform.localPosition = Vector3.zero;
            playerVisual.color = playerRenderer.color;
        }
        if (enemyVisual != null)
        {
            enemyVisual.transform.localPosition = Vector3.zero;
            enemyVisual.color = enemyRenderer.color;
        }
        if (slash != null) slash.enabled = false;
    }

    private void OnDisable() => ResetPose();

    private void OnDestroy()
    {
        if (slash != null) Destroy(slash.gameObject);
    }
}
