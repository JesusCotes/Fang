using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

// Busca posiciones cercanas sobre el NavMesh y comprueba el espacio físico 2D.
public static class WorldBattlePositioning
{
    public struct Reservation
    {
        public BaseCharacter Actor;
        public Vector3 Position;
        public Reservation(BaseCharacter actor, Vector3 position) { Actor = actor; Position = position; }
    }

    private static bool ConflictsWithReservations(BaseCharacter actor, Vector3 position, IReadOnlyList<Reservation> reservations)
    {
        if (reservations == null) return false;
        Bounds visual = VisualBoundsAt(actor, position);
        for (int i = 0; i < reservations.Count; i++)
        {
            var reserved = reservations[i];
            if (reserved.Actor != null && reserved.Actor != actor &&
                VisualOverlap(visual, VisualBoundsAt(reserved.Actor, reserved.Position), .12f)) return true;
        }
        return false;
    }
    // Busca un punto de aparición conectado al área del jugador para un compañero.
    public static bool TryCompanionSpawn(BaseCharacter player, BaseCharacter prefab, IReadOnlyList<BaseCharacter> occupied,
        float spacing, LayerMask obstacles, out Vector3 position)
    {
        position = player.transform.position;
        Bounds shape = VisualBoundsAt(player, player.transform.position);
        var sprite = prefab.GetComponentInChildren<SpriteRenderer>();
        if (sprite != null && sprite.sprite != null)
        {
            Bounds local = sprite.sprite.bounds;
            Vector3 center = sprite.transform.TransformPoint(local.center);
            Vector3 scale = sprite.transform.lossyScale;
            Vector3 size = Vector3.Scale(local.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            shape = new Bounds(center - prefab.transform.position + player.transform.position, size);
        }
        float radius = Mathf.Max(PartyNavigation.BodyRadius(prefab), .25f);
        Vector2 bodyOffset = PartyNavigation.BodyOffset(prefab);
        for (int ring = 1; ring <= 4; ring++)
        for (int angle = 0; angle < 360; angle += 30)
        {
            Vector3 point = player.transform.position +
                Quaternion.Euler(0, 0, 180 + angle) * Vector3.right * Mathf.Max(1.5f, spacing) * ring;
            if (!NavMesh.SamplePosition(point, out var hit, .4f, NavMesh.AllAreas) ||
                Vector2.Distance(point, hit.position) > .4f ||
                Blocked((Vector2)hit.position + bodyOffset, radius, obstacles, player, player)) continue;
            Bounds visual = shape;
            visual.center += hit.position - player.transform.position;
            bool overlap = false;
            foreach (var other in occupied)
                if (other != null && other.gameObject.activeInHierarchy &&
                    VisualOverlap(visual, VisualBoundsAt(other, other.transform.position), .18f))
                { overlap = true; break; }
            if (overlap) continue;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(player.transform.position, hit.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete ||
                !ValidEnds(path.corners, player.transform.position, hit.position) ||
                !ClearRoute(path.corners, player, player, obstacles)) continue;
            position = hit.position;
            return true;
        }
        return false;
    }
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

    public static bool TryPlanAt(BaseCharacter player, BaseCharacter enemy, Vector3 playerPosition,
        Vector3 enemyPosition, LayerMask obstacles, out NavMeshPath playerPath, out Vector3 enemyTarget)
    {
        playerPath = null;
        enemyTarget = enemy.transform.position;
        if (enemy.agent == null || !enemy.agent.isActiveAndEnabled || !enemy.agent.isOnNavMesh ||
            !NavMesh.SamplePosition(playerPosition, out var a, .4f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(enemyPosition, out var b, .4f, NavMesh.AllAreas) ||
            Vector2.Distance(a.position, playerPosition) > .4f || Vector2.Distance(b.position, enemyPosition) > .4f ||
            Blocked(a.position, player.characterData.characterRadius, obstacles, player, enemy) ||
            Blocked(b.position, enemy.characterData.characterRadius, obstacles, player, enemy) ||
            VisualOverlap(VisualBoundsAt(player, a.position), VisualBoundsAt(enemy, b.position), .12f)) return false;
        var path = new NavMeshPath();
        var other = new NavMeshPath();
        if (!NavMesh.CalculatePath(player.transform.position, a.position, NavMesh.AllAreas, path) ||
            path.status != NavMeshPathStatus.PathComplete || !enemy.agent.CalculatePath(b.position, other) ||
            other.status != NavMeshPathStatus.PathComplete || !ValidEnds(path.corners, player.transform.position, a.position) ||
            !ValidEnds(other.corners, enemy.transform.position, b.position) ||
            !ClearRoute(path.corners, player, enemy, obstacles) || !ClearRoute(other.corners, enemy, player, obstacles)) return false;
        playerPath = path;
        enemyTarget = b.position;
        return true;
    }

    public static bool TryReservedPosition(BaseCharacter actor, BaseCharacter player,
        IReadOnlyList<BaseCharacter> participants, Vector3 requested, LayerMask obstacles, out Vector3 destination,
        IReadOnlyList<Reservation> reservations = null)
    {
        destination = actor.transform.position;
        if (actor.agent == null || !actor.agent.isActiveAndEnabled || !actor.agent.isOnNavMesh ||
            !NavMesh.SamplePosition(requested, out var hit, .4f, NavMesh.AllAreas) ||
            Vector2.Distance(requested, hit.position) > .4f ||
            !BattleApproachPlanner.CanLand(actor, hit.position, obstacles) ||
            ConflictsWithReservations(actor, hit.position, reservations)) return false;
        Bounds visual = VisualBoundsAt(actor, hit.position);
        foreach (var other in participants)
            if (other != null && other != actor && other.gameObject.activeInHierarchy &&
                VisualOverlap(visual, VisualBoundsAt(other, other.transform.position), .12f)) return false;
        var path = new NavMeshPath();
        if (!actor.agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete ||
            !ValidEnds(path.corners, actor.transform.position, hit.position) ||
            !ClearRoute(path.corners, actor, player, obstacles)) return false;
        destination = hit.position;
        return true;
    }

    // Busca una posición adicional libre alrededor del jugador para encuentros grupales.
    public static bool TryPlanAdditional(BaseCharacter actor, BaseCharacter player,
        IReadOnlyList<BaseCharacter> participants, float spacing, LayerMask obstacles, out Vector3 destination,
        IReadOnlyList<Reservation> reservations = null)
    {
        destination = actor.transform.position;
        if (actor.agent == null || !actor.agent.isActiveAndEnabled || !actor.agent.isOnNavMesh) return false;
        var landingShape = BattleApproachPlanner.CaptureLandingShape(actor);
        float best = float.PositiveInfinity;
        bool found = false;
        foreach (float radius in new[] { spacing * .4f, spacing * .65f, spacing, spacing * 1.5f, spacing * 2f })
        for (int angle = 0; angle < 360; angle += 30)
        {
            Vector3 point = player.transform.position + Quaternion.Euler(0, 0, angle) * Vector3.right * radius;
            if (!NavMesh.SamplePosition(point, out var hit, .4f, NavMesh.AllAreas) ||
                Vector2.Distance(point, hit.position) > .4f ||
                !BattleApproachPlanner.CanLand(actor, hit.position, obstacles, landingShape) ||
                ConflictsWithReservations(actor, hit.position, reservations)) continue;
            Bounds visual = VisualBoundsAt(actor, hit.position);
            bool overlap = false;
            foreach (var other in participants)
                if (other != null && other != actor && other.gameObject.activeInHierarchy &&
                    VisualOverlap(visual, VisualBoundsAt(other, other.transform.position), .12f)) { overlap = true; break; }
            if (overlap) continue;
            var path = new NavMeshPath();
            if (!actor.agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete ||
                !ValidEnds(path.corners, actor.transform.position, hit.position) ||
                !ClearRoute(path.corners, actor, player, obstacles)) continue;
            float length = Length(path.corners);
            if (length > Mathf.Max(2, Vector2.Distance(actor.transform.position, hit.position) * 2 + 1)) continue;
            float cost = length + Mathf.Abs(radius - spacing * 1.5f);
            if (cost >= best) continue;
            best = cost;
            destination = hit.position;
            found = true;
        }
        return found;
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
                if (!hit.collider.isTrigger && !hit.transform.IsChildOf(actor.transform) && !hit.transform.IsChildOf(other.transform) &&
                    !PartyNavigation.LeavingOverlap(hit, (Vector2)corners[i - 1] + offset, delta.normalized))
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
