using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Planifica el recorrido visual alrededor del objetivo sin mover los cuerpos del combate.
public static class BattleApproachPlanner
{
    private static readonly float[] Angles = { 0, 30, -30, 60, -60 };

    // La proyección sobre la malla puede cambiar de lado un destino válido.
    // Comprueba tanto el centro físico como la posición usada para mirar al rival.
    private static bool SameSide(Vector2 origin, Vector2 end, Vector2 offset,
        Vector2 targetCenter, Vector2 targetPosition)
    {
        return Vector2.Dot(origin + offset - targetCenter, end + offset - targetCenter) > 0f &&
               Vector2.Dot(origin - targetPosition, end - targetPosition) > 0f;
    }

    // Calcula de antemano un rodeo transitable para el cuerpo completo.
    public static bool TryFormationDetour(BaseCharacter actor, Vector3 destination, LayerMask obstacles,
        out List<Vector2> waypoints)
    {
        waypoints = null;
        Vector2 offset = PartyNavigation.BodyOffset(actor);
        Vector2 start = (Vector2)actor.transform.position + offset;
        Vector2 goal = (Vector2)destination + offset;
        float z = actor.transform.position.z;
        if (!NavMesh.SamplePosition(new Vector3(start.x, start.y, z), out var first, .3f, NavMesh.AllAreas) ||
            Vector2.Distance(start, first.position) > .3f ||
            !NavMesh.SamplePosition(new Vector3(goal.x, goal.y, z), out var last, .3f, NavMesh.AllAreas) ||
            Vector2.Distance(goal, last.position) > .3f) return false;
        if (!TryGridRoute(start, last.position, offset, PartyNavigation.BodyRadius(actor), actor,
            obstacles, first.position, out var roots)) return false;
        if (Vector2.Distance(roots[roots.Count - 1], destination) > .3f) return false;
        waypoints = roots;
        return true;
    }

    public static bool InReach(BaseCharacter actor, BaseCharacter target, float tolerance = .2f)
    {
        if (actor == target) return true;
        Vector2 a = (Vector2)actor.transform.position + PartyNavigation.BodyOffset(actor);
        Vector2 b = (Vector2)target.transform.position + PartyNavigation.BodyOffset(target);
        return Vector2.Distance(a, b) <= PartyNavigation.BodyRadius(actor) + PartyNavigation.BodyRadius(target) + .18f + tolerance;
    }

    public static bool CanTraverse(BaseCharacter actor, Vector2 from, Vector2 to, LayerMask mask, bool jump)
    {
        Vector2 offset = PartyNavigation.BodyOffset(actor);
        return ClearSegment(from + offset, to + offset, PartyNavigation.BodyRadius(actor), actor, mask, jump);
    }

    // Conserva la geometría antes de desactivar los colliders durante un salto.
    public struct LandingShape
    {
        public Vector2 Offset, Size;
        public float Radius, Angle;
        public int Kind;
        public CapsuleDirection2D CapsuleDirection;
    }

    public static LandingShape CaptureLandingShape(BaseCharacter actor)
    {
        var shape = new LandingShape { Offset = PartyNavigation.BodyOffset(actor), Radius = PartyNavigation.BodyRadius(actor) };
        foreach (var body in actor.GetComponentsInChildren<Collider2D>(true))
        {
            if (!body.enabled || body.isTrigger || body.GetComponentInParent<BaseCharacter>() != actor) continue;
            Vector3 scale = body.transform.lossyScale;
            Vector2 absoluteScale = new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            shape.Offset = (Vector2)body.transform.TransformPoint(body.offset) - (Vector2)actor.transform.position;
            shape.Angle = body.transform.eulerAngles.z;
            if (body is BoxCollider2D box) { shape.Kind = 1; shape.Size = Vector2.Scale(box.size, absoluteScale); }
            else if (body is CapsuleCollider2D capsule)
            { shape.Kind = 2; shape.Size = Vector2.Scale(capsule.size, absoluteScale); shape.CapsuleDirection = capsule.direction; }
            else if (body is CircleCollider2D circle)
            { shape.Kind = 0; shape.Radius = circle.radius * Mathf.Max(absoluteScale.x, absoluteScale.y); }
            break;
        }
        return shape;
    }

    public static bool CanLand(BaseCharacter actor, Vector2 position, LayerMask mask) =>
        CanLand(actor, position, mask, CaptureLandingShape(actor));

    public static bool CanLand(BaseCharacter actor, Vector2 position, LayerMask mask, LandingShape shape)
    {
        Vector2 center = position + shape.Offset;
        Collider2D[] hits = shape.Kind == 1 ? Physics2D.OverlapBoxAll(center, shape.Size, shape.Angle) :
            shape.Kind == 2 ? Physics2D.OverlapCapsuleAll(center, shape.Size, shape.CapsuleDirection, shape.Angle) :
            Physics2D.OverlapCircleAll(center, shape.Radius);
        foreach (var collider in hits)
        {
            if (collider.isTrigger) continue;
            var character = collider.GetComponentInParent<BaseCharacter>();
            if (character == actor) continue;
            if (character != null || (mask.value & (1 << collider.gameObject.layer)) != 0) return false;
        }
        return true;
    }

    public static bool TryReturnPosition(BaseCharacter actor, Vector2 home, LayerMask mask, out Vector2 position)
    {
        position = home;
        var shape = CaptureLandingShape(actor);
        if (CanLand(actor, home, mask, shape)) return true;
        Vector2 current = actor.CurrentType == CharacterType.Player && actor.rb != null ? actor.rb.position : (Vector2)actor.transform.position;
        float best = float.PositiveInfinity;
        for (int ring = 1; ring <= 6; ring++)
        for (int angle = 0; angle < 360; angle += 30)
        {
            Vector2 candidate = home + (Vector2)(Quaternion.Euler(0, 0, angle) * Vector3.right) * (ring * .25f);
            if (actor.CurrentType != CharacterType.Player)
            {
                if (actor.agent == null || !actor.agent.isActiveAndEnabled || !actor.agent.isOnNavMesh ||
                    !NavMesh.SamplePosition(new Vector3(candidate.x, candidate.y, actor.transform.position.z), out var hit, .2f, actor.agent.areaMask) ||
                    Vector2.Distance(candidate, hit.position) > .2f) continue;
                candidate = hit.position;
            }
            if (!CanLand(actor, candidate, mask, shape) || !CanTraverse(actor, current, candidate, mask, true)) continue;
            float cost = Vector2.Distance(home, candidate) + .01f * Vector2.Distance(current, candidate);
            if (cost >= best) continue;
            best = cost;
            position = candidate;
        }
        return !float.IsPositiveInfinity(best);
    }

    // El salto elige un punto de aterrizaje cercano al objetivo sin seguir las esquinas de la ruta a pie.
    public static bool TryDirectJump(BaseCharacter actor, BaseCharacter target, LayerMask obstacles, out Vector2 landing, bool ignoreMinimumDistance = false)
    {
        landing = default;
        Vector2 origin = actor.CurrentType == CharacterType.Player && actor.rb != null
            ? actor.rb.position : (Vector2)actor.transform.position;
        Vector2 offset = PartyNavigation.BodyOffset(actor);
        Vector2 center = origin + offset;
        Vector2 targetCenter = (Vector2)target.transform.position + PartyNavigation.BodyOffset(target);
        Vector2 radial = center - targetCenter;
        if (radial.sqrMagnitude < .001f) return false;
        radial.Normalize();
        float separation = PartyNavigation.BodyRadius(actor) + PartyNavigation.BodyRadius(target) + .18f;
        if (!ignoreMinimumDistance && Vector2.Distance(center, targetCenter) - separation < actor.characterData.battleJumpMinDistance)
            return false;
        var navCenter = new Vector3(center.x, center.y, actor.transform.position.z);
        bool hasNav = NavMesh.SamplePosition(navCenter, out NavMeshHit startHit, .75f, NavMesh.AllAreas)
            && Vector2.Distance(startHit.position, center) <= .75f;
        for (int i = 0; i < Angles.Length; i++)
        {
            Vector2 direction = (Vector2)(Quaternion.Euler(0, 0, Angles[i]) * radial);
            Vector2 end = targetCenter + direction * separation - offset;
            if (hasNav)
            {
                Vector2 endCenter = end + offset;
                var request = new Vector3(endCenter.x, endCenter.y, startHit.position.z);
                if (!NavMesh.SamplePosition(request, out NavMeshHit hit, .25f, NavMesh.AllAreas) ||
                    Vector2.Distance(hit.position, endCenter) > .25f) continue;
                end = (Vector2)hit.position - offset;
            }
            else if (actor.CurrentType != CharacterType.Player) continue;
            if (!SameSide(origin, end, offset, targetCenter, target.transform.position) ||
                Vector2.Distance(end + offset, targetCenter) < separation - .08f ||
                Vector2.Distance(origin, end) < Mathf.Max(.1f, actor.characterData.battleJumpMinDistance) ||
                !CanLand(actor, end, obstacles)) continue;
            landing = end;
            return true;
        }
        return false;
    }

    public static List<Vector2> Plan(BaseCharacter actor, BaseCharacter target, LayerMask obstacles, out bool jump)
    {
        jump = false;
        var empty = new List<Vector2>();
        if (actor == target) return empty;
        Vector2 origin = actor.transform.position;
        Vector2 bodyOffset = PartyNavigation.BodyOffset(actor);
        Vector2 center = origin + bodyOffset;
        Vector2 targetCenter = (Vector2)target.transform.position + PartyNavigation.BodyOffset(target);
        float radius = PartyNavigation.BodyRadius(actor);
        float separation = radius + PartyNavigation.BodyRadius(target) + .18f;
        Vector2 fromTarget = center - targetCenter;
        if (fromTarget.magnitude <= separation + .03f) return empty;
        fromTarget.Normalize();

        // La malla debe guiar el centro del collider. El origen de Link está desplazado.
        var navCenter = new Vector3(center.x, center.y, actor.transform.position.z);
        bool hasNav = NavMesh.SamplePosition(navCenter, out NavMeshHit startHit, .75f, NavMesh.AllAreas)
            && Vector2.Distance(startHit.position, center) <= .75f;
        List<Vector2> jumpRoute = null;
        var gridGoals = new List<Vector2>();
        foreach (float angle in Angles)
        {
            Vector2 radial = (Vector2)(Quaternion.Euler(0, 0, angle) * fromTarget);
            Vector2 end = targetCenter + radial * separation - bodyOffset;
            if (!ClearLanding(end + bodyOffset, radius, actor, obstacles)) continue;

            if (hasNav)
            {
                Vector2 endCenter = end + bodyOffset;
                Vector3 requested = new Vector3(endCenter.x, endCenter.y, startHit.position.z);
                if (!NavMesh.SamplePosition(requested, out NavMeshHit endHit, .3f, NavMesh.AllAreas) ||
                    Vector2.Distance(endHit.position, endCenter) > .3f) continue;
                end = (Vector2)endHit.position - bodyOffset;
                if (!SameSide(origin, end, bodyOffset, targetCenter, target.transform.position)) continue;
                if (Vector2.Distance(end + bodyOffset, targetCenter) < separation - .08f) continue;
                if (gridGoals.Count < 3) gridGoals.Add(end + bodyOffset);
                var path = new NavMeshPath();
                if (NavMesh.CalculatePath(startHit.position, endHit.position, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete)
                {
                    var points = new List<Vector2> { origin };
                    foreach (Vector3 corner in path.corners) AddPoint(points, (Vector2)corner - bodyOffset);
                    AddPoint(points, end);
                    if (ClearRoute(points, bodyOffset, radius, actor, obstacles)) return Offsets(points, origin);
                    // Una puerta, caja o personaje puede bloquear una ruta de la malla estática.
                    if (TryDetour(points, bodyOffset, radius, actor, obstacles, startHit.position, out var detour))
                        return Offsets(detour, origin);
                }
            }
            else
            {
                var direct = new List<Vector2> { origin, end };
                if (!SameSide(origin, end, bodyOffset, targetCenter, target.transform.position)) continue;
                if (ClearRoute(direct, bodyOffset, radius, actor, obstacles)) return Offsets(direct, origin);
            }

            // El salto permite pasar sobre otros personajes si la línea está libre de paredes.
            if (jumpRoute == null && ClearSegment(origin + bodyOffset, end + bodyOffset, radius, actor, obstacles, true) &&
                (!hasNav || NavStraight(startHit.position, end + bodyOffset)))
                jumpRoute = new List<Vector2> { Vector2.zero, end - origin };
        }
        // La malla puede pasar demasiado cerca de un borde para el collider real.
        // Busca un rodeo local con el radio del cuerpo antes de recurrir al salto.
        if (hasNav)
            foreach (Vector2 goal in gridGoals)
                if (TryGridRoute(center, goal, bodyOffset, radius, actor, obstacles, startHit.position, out var gridRoute))
                    return Offsets(gridRoute, origin);
        if (jumpRoute != null) { jump = true; return jumpRoute; }
        return empty;
    }

    private static bool TryGridRoute(Vector2 start, Vector2 goal, Vector2 offset, float radius,
        BaseCharacter actor, LayerMask mask, Vector3 navStart, out List<Vector2> route)
    {
        route = null;
        Vector2 navOrigin = navStart;
        if (!ClearSegment(start, navOrigin, radius, actor, mask, false)) return false;
        const float step = .35f;
        const int maxVisited = 2200;
        var open = new List<Vector2Int> { Vector2Int.zero };
        var closed = new HashSet<Vector2Int>();
        var cost = new Dictionary<Vector2Int, float> { { Vector2Int.zero, 0f } };
        var positions = new Dictionary<Vector2Int, Vector2> { { Vector2Int.zero, navOrigin } };
        var parent = new Dictionary<Vector2Int, Vector2Int>();
        float limit = Vector2.Distance(start, goal) + 5f;
        while (open.Count > 0 && closed.Count < maxVisited)
        {
            int bestIndex = 0;
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < open.Count; i++)
            {
                var key = open[i];
                float score = cost[key] + Vector2.Distance(positions[key], goal);
                if (score < bestScore) { bestScore = score; bestIndex = i; }
            }
            Vector2Int current = open[bestIndex];
            open.RemoveAt(bestIndex);
            if (!closed.Add(current)) continue;
            Vector2 here = positions[current];
            if (Vector2.Distance(here, goal) <= step * 1.5f &&
                ClearSegment(here, goal, radius, actor, mask, false) && NavStraight(
                    new Vector3(here.x, here.y, navStart.z), goal))
            {
                var centers = new List<Vector2> { goal, here };
                while (parent.TryGetValue(current, out var previous))
                {
                    current = previous;
                    centers.Add(positions[current]);
                }
                centers.Reverse();
                centers.Insert(0, start);
                // Elimina pasos intermedios cuando el segmento completo está libre.
                var roots = new List<Vector2> { start - offset };
                int index = 0;
                while (index < centers.Count - 1)
                {
                    int next = centers.Count - 1;
                    while (next > index + 1 &&
                        (!ClearSegment(centers[index], centers[next], radius, actor, mask, false) ||
                         !NavStraight(new Vector3(centers[index].x, centers[index].y, navStart.z), centers[next]))) next--;
                    AddPoint(roots, centers[next] - offset);
                    index = next;
                }
                route = roots;
                return route.Count > 1;
            }
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;
                var next = current + new Vector2Int(x, y);
                if (closed.Contains(next)) continue;
                Vector2 requested = navOrigin + new Vector2(next.x, next.y) * step;
                if (Vector2.Distance(navOrigin, requested) + Vector2.Distance(requested, goal) > limit * 2f) continue;
                if (!positions.TryGetValue(next, out Vector2 point))
                {
                    if (!NavMesh.SamplePosition(new Vector3(requested.x, requested.y, navStart.z), out NavMeshHit sample, .08f, NavMesh.AllAreas) ||
                        Vector2.Distance(sample.position, requested) > .08f) continue;
                    point = sample.position;
                }
                if (!ClearLanding(point, radius, actor, mask) || !ClearSegment(here, point, radius, actor, mask, false) ||
                    NavMesh.Raycast(new Vector3(here.x, here.y, navStart.z), new Vector3(point.x, point.y, navStart.z), out _, NavMesh.AllAreas)) continue;
                float nextCost = cost[current] + Vector2.Distance(here, point);
                if (cost.TryGetValue(next, out float oldCost) && oldCost <= nextCost) continue;
                cost[next] = nextCost;
                positions[next] = point;
                parent[next] = current;
                if (!open.Contains(next)) open.Add(next);
            }
        }
        return false;
    }

    private static void AddPoint(List<Vector2> points, Vector2 point)
    {
        if (Vector2.Distance(points[points.Count - 1], point) > .01f) points.Add(point);
    }

    private static List<Vector2> Offsets(List<Vector2> points, Vector2 origin)
    {
        var offsets = new List<Vector2>();
        foreach (Vector2 point in points) offsets.Add(point - origin);
        return offsets;
    }

    private static bool NavStraight(Vector3 start, Vector2 end)
    {
        Vector3 destination = new Vector3(end.x, end.y, start.z);
        return NavMesh.SamplePosition(destination, out NavMeshHit hit, .3f, NavMesh.AllAreas) &&
            Vector2.Distance(hit.position, end) <= .3f &&
            !NavMesh.Raycast(start, hit.position, out _, NavMesh.AllAreas);
    }

    private static bool ClearLanding(Vector2 center, float radius, BaseCharacter actor, LayerMask mask)
    {
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(center, radius))
        {
            if (collider.isTrigger) continue;
            var character = collider.GetComponentInParent<BaseCharacter>();
            if (character == actor) continue;
            if (character != null || (mask.value & (1 << collider.gameObject.layer)) != 0) return false;
        }
        return true;
    }

    private static bool ClearSegment(Vector2 from, Vector2 to, float radius, BaseCharacter actor,
        LayerMask mask, bool jump, out Collider2D blocked)
    {
        blocked = null;
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < .0001f) return true;
        float nearest = float.PositiveInfinity;
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(from, radius, delta.normalized, delta.magnitude))
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            var character = hit.collider.GetComponentInParent<BaseCharacter>();
            if (character == actor || (jump && character != null)) continue;
            if (character == null && (mask.value & (1 << hit.collider.gameObject.layer)) == 0) continue;
            if (PartyNavigation.LeavingOverlap(hit, from, delta.normalized)) continue;
            if (hit.distance < nearest) { nearest = hit.distance; blocked = hit.collider; }
        }
        return blocked == null;
    }

    private static bool ClearSegment(Vector2 from, Vector2 to, float radius, BaseCharacter actor, LayerMask mask, bool jump)
        => ClearSegment(from, to, radius, actor, mask, jump, out _);

    private static bool ClearRoute(List<Vector2> points, Vector2 offset, float radius, BaseCharacter actor, LayerMask mask)
    {
        for (int i = 1; i < points.Count; i++)
            if (!ClearSegment(points[i - 1] + offset, points[i] + offset, radius, actor, mask, false)) return false;
        return points.Count > 1;
    }

    private static bool TryDetour(List<Vector2> points, Vector2 offset, float radius, BaseCharacter actor,
        LayerMask mask, Vector3 navStart, out List<Vector2> result)
    {
        result = null;
        // Rodeo local por las esquinas de un obstáculo que no está reflejado en la malla.
        for (int i = 1; i < points.Count; i++)
        {
            if (ClearSegment(points[i - 1] + offset, points[i] + offset, radius, actor, mask, false, out Collider2D block)) continue;
            Bounds bounds = block.bounds;
            float pad = radius + .12f;
            var corners = new List<Vector2>();
            foreach (float x in new[] { bounds.min.x - pad, bounds.max.x + pad })
            foreach (float y in new[] { bounds.min.y - pad, bounds.max.y + pad })
            {
                Vector2 corner = new Vector2(x, y) - offset;
                Vector2 center = corner + offset;
                var p = new Vector3(center.x, center.y, navStart.z);
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, .12f, NavMesh.AllAreas) &&
                    Vector2.Distance(hit.position, center) <= .12f) corners.Add((Vector2)hit.position - offset);
            }
            float best = float.PositiveInfinity;
            foreach (Vector2 a in corners)
            foreach (Vector2 b in corners)
            {
                var candidate = new List<Vector2>();
                for (int j = 0; j < i; j++) candidate.Add(points[j]);
                AddPoint(candidate, a); AddPoint(candidate, b);
                for (int j = i; j < points.Count; j++) AddPoint(candidate, points[j]);
                if (!ClearRoute(candidate, offset, radius, actor, mask)) continue;
                bool onNav = true;
                float length = 0;
                for (int j = 1; j < candidate.Count; j++)
                {
                    Vector2 center = candidate[j - 1] + offset;
                    var from = new Vector3(center.x, center.y, navStart.z);
                    if (!NavStraight(from, candidate[j] + offset)) { onNav = false; break; }
                    length += Vector2.Distance(candidate[j - 1], candidate[j]);
                }
                if (onNav && length < best) { best = length; result = candidate; }
            }
            return result != null;
        }
        return false;
    }
}
