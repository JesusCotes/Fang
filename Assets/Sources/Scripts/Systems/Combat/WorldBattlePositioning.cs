using UnityEngine;
using UnityEngine.AI;

// Busca posiciones cercanas sobre el NavMesh y comprueba el espacio físico 2D.
public static class WorldBattlePositioning
{
    private static readonly float[] Angles = { 0f, 30f, -30f, 60f, -60f, 90f };
    private static readonly Vector2[] CenterOffsets = { Vector2.zero, Vector2.left, Vector2.right,
        Vector2.up, Vector2.down, new Vector2(-1.5f, 1), new Vector2(1.5f, 1),
        new Vector2(-1.5f, -1), new Vector2(1.5f, -1) };

    public static bool TryPlan(BaseCharacter player, BaseCharacter enemy, float spacing,
        LayerMask obstacles, out NavMeshPath playerPath, out Vector3 enemyTarget)
    {
        playerPath = null;
        enemyTarget = enemy.transform.position;
        if (enemy.agent == null || !enemy.agent.isActiveAndEnabled || !enemy.agent.isOnNavMesh || spacing <= 0f)
            return false;

        Vector3 center = (player.transform.position + enemy.transform.position) * 0.5f;
        Vector2 axis = (Vector2)(player.transform.position - enemy.transform.position);
        axis = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector2.left;
        float bestCost = float.PositiveInfinity;
        foreach (Vector2 offset in CenterOffsets)
        foreach (float distance in new[] { spacing, spacing * 0.75f, spacing * 0.5f, spacing * 0.3f, spacing * 0.15f })
        foreach (float angle in Angles)
        {
            Vector2 direction = (Vector2)(Quaternion.Euler(0f, 0f, angle) * axis);
            Vector3 localCenter = center + (Vector3)offset;
            Vector3 a = localCenter + (Vector3)(direction * distance);
            Vector3 b = localCenter - (Vector3)(direction * distance);
            if (!NavMesh.SamplePosition(a, out NavMeshHit pa, 0.5f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(b, out NavMeshHit pb, 0.5f, NavMesh.AllAreas)) continue;
            if (Vector2.Distance(a, pa.position) > 0.5f || Vector2.Distance(b, pb.position) > 0.5f ||
                Vector2.Distance(pa.position, pb.position) < 1f ||
                Blocked(pa.position, player.characterData.characterRadius, obstacles, player, enemy) ||
                Blocked(pb.position, enemy.characterData.characterRadius, obstacles, player, enemy)) continue;

            // Los colliders suelen cubrir los pies. Comprobamos también los sprites completos.
            Bounds playerVisual = VisualBoundsAt(player, pa.position);
            Bounds enemyVisual = VisualBoundsAt(enemy, pb.position);
            if (VisualOverlap(playerVisual, enemyVisual, .12f)) continue;

            var path = new NavMeshPath();
            var enemyPath = new NavMeshPath();
            if (!NavMesh.CalculatePath(player.transform.position, pa.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete ||
                !enemy.agent.CalculatePath(pb.position, enemyPath) ||
                enemyPath.status != NavMeshPathStatus.PathComplete) continue;

            Vector3[] pc = path.corners, ec = enemyPath.corners;
            if (!ValidEnds(pc, player.transform.position, pa.position) ||
                !ValidEnds(ec, enemy.transform.position, pb.position) ||
                !ClearRoute(pc, player, enemy, obstacles) || !ClearRoute(ec, enemy, player, obstacles)) continue;

            float playerLength = Length(pc), enemyLength = Length(ec);
            if (playerLength > Mathf.Max(2f, Vector2.Distance(player.transform.position, pa.position) * 2f + 1f) ||
                enemyLength > Mathf.Max(2f, Vector2.Distance(enemy.transform.position, pb.position) * 2f + 1f)) continue;

            // Preferimos separación horizontal y movimientos cortos. En pasillos se admite
            // separación vertical si los sprites completos caben sin superponerse.
            float cost = playerLength + enemyLength + (spacing - distance) * 5f +
                Mathf.Abs(direction.y) * 1.5f + offset.magnitude * .5f +
                ScreenOverflowCost(playerVisual, enemyVisual, (pa.position + pb.position) * .5f);
            if (cost >= bestCost) continue;
            bestCost = cost;
            playerPath = path;
            enemyTarget = pb.position;
        }
        return playerPath != null;
    }

    private static Bounds VisualBoundsAt(BaseCharacter actor, Vector3 position)
    {
        var sprite = actor.GetComponentInChildren<SpriteRenderer>();
        Bounds bounds = sprite != null ? sprite.bounds : new Bounds(actor.transform.position, Vector3.one);
        bounds.center += position - actor.transform.position;
        return bounds;
    }

    private static bool VisualOverlap(Bounds a, Bounds b, float margin)
    {
        return a.min.x < b.max.x + margin && a.max.x + margin > b.min.x &&
            a.min.y < b.max.y + margin && a.max.y + margin > b.min.y;
    }

    // Estima el espacio disponible con el zoom actual de la cámara.
    private static float ScreenOverflowCost(Bounds a, Bounds b, Vector3 center)
    {
        var camera = Camera.main;
        if (camera == null || !camera.orthographic) return 0;
        float halfHeight = camera.orthographicSize;
        float halfWidth = halfHeight * camera.aspect;
        if (halfHeight <= 0 || halfWidth <= 0) return 0;
        float cost = 0;
        foreach (Bounds bounds in new[] { a, b })
        {
            Vector3 delta = bounds.center - center;
            Vector3 ext = bounds.extents;
            float x = Vector3.Dot(delta, camera.transform.right) / (2 * halfWidth) + .5f;
            float y = Vector3.Dot(delta, camera.transform.up) / (2 * halfHeight) + .5f;
            float rx = (Mathf.Abs(camera.transform.right.x) * ext.x + Mathf.Abs(camera.transform.right.y) * ext.y) / (2 * halfWidth);
            float ry = (Mathf.Abs(camera.transform.up.x) * ext.x + Mathf.Abs(camera.transform.up.y) * ext.y) / (2 * halfHeight);
            cost += (Mathf.Max(0, .04f - (x - rx)) + Mathf.Max(0, x + rx - .96f) +
                Mathf.Max(0, .25f - (y - ry)) + Mathf.Max(0, y + ry - .82f)) * 100f;
        }
        return cost;
    }

    private static bool ValidEnds(Vector3[] corners, Vector3 start, Vector3 end)
    {
        return corners.Length > 0 && Vector2.Distance(corners[0], start) <= 0.5f &&
            Vector2.Distance(corners[corners.Length - 1], end) <= 0.5f;
    }

    private static float Length(Vector3[] corners)
    {
        float length = 0f;
        for (int i = 1; i < corners.Length; i++) length += Vector2.Distance(corners[i - 1], corners[i]);
        return length;
    }

    private static bool ClearRoute(Vector3[] corners, BaseCharacter actor, BaseCharacter other, LayerMask mask)
    {
        Collider2D body = null;
        foreach (Collider2D collider in actor.GetComponentsInChildren<Collider2D>())
            if (collider.enabled && !collider.isTrigger) { body = collider; break; }
        Vector2 offset = body != null ? (Vector2)(body.bounds.center - actor.transform.position) : actor.characterData.raycastOffset;
        float radius = Mathf.Max(0.05f, actor.characterData.characterRadius);
        if (body != null) radius = Mathf.Max(radius, Mathf.Min(body.bounds.extents.x, body.bounds.extents.y));
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 delta = (Vector2)(corners[i] - corners[i - 1]);
            if (delta.sqrMagnitude < 0.0001f) continue;
            foreach (RaycastHit2D hit in Physics2D.CircleCastAll((Vector2)corners[i - 1] + offset, radius,
                         delta.normalized, delta.magnitude, mask))
                if (!hit.collider.isTrigger && !hit.transform.IsChildOf(actor.transform) && !hit.transform.IsChildOf(other.transform))
                    return false;
        }
        return true;
    }

    private static bool Blocked(Vector3 point, float radius, LayerMask mask, BaseCharacter player, BaseCharacter enemy)
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, radius, mask))
            if (!hit.isTrigger && !hit.transform.IsChildOf(player.transform) && !hit.transform.IsChildOf(enemy.transform)) return true;
        return false;
    }
}
