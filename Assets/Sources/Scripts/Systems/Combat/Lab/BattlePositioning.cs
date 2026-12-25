using UnityEngine;

// Busca posiciones alcanzables en el plano XY sin atravesar obstáculos 2D.
public static class BattlePositioning
{
    private static readonly float[] Angles = { 0f, 30f, -30f, 60f, -60f, 90f };
    private static readonly float[] Spacings = { 1.6f, 1.25f, 0.95f };

    public static bool TryFind(Vector2 player, Vector2 enemy, CircleCollider2D playerCollider,
        CircleCollider2D enemyCollider, out Vector2 playerTarget, out Vector2 enemyTarget)
    {
        Vector2 center = (player + enemy) * 0.5f;
        Vector2 direction = (player - enemy).normalized;
        if (direction.sqrMagnitude < 0.01f) direction = Vector2.left;
        Vector2 offset = playerCollider.offset;
        float radius = Mathf.Max(playerCollider.radius, enemyCollider.radius);

        foreach (float spacing in Spacings)
        foreach (float angle in Angles)
        {
            Vector2 axis = (Vector2)(Quaternion.Euler(0f, 0f, angle) * direction);
            Vector2 a = center + axis * spacing;
            Vector2 b = center - axis * spacing;
            if (!ClearPath(player + offset, a + offset, radius, playerCollider, enemyCollider) ||
                !ClearPath(enemy + offset, b + offset, radius, playerCollider, enemyCollider)) continue;

            playerTarget = a;
            enemyTarget = b;
            return true;
        }

        playerTarget = player;
        enemyTarget = enemy;
        return false;
    }

    private static bool ClearPath(Vector2 from, Vector2 to, float radius,
        Collider2D player, Collider2D enemy)
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(to, radius))
            if (hit != player && hit != enemy && !hit.isTrigger) return false;

        Vector2 delta = to - from;
        if (delta.sqrMagnitude < 0.0001f) return true;
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(from, radius, delta.normalized, delta.magnitude))
            if (hit.collider != player && hit.collider != enemy && !hit.collider.isTrigger) return false;
        return true;
    }
}
