using UnityEngine;
using UnityEngine.AI;

// La malla del mapa puede ser estática mientras puertas y cajas cambian de lugar.
public static class PartyNavigation
{
    public static float BodyRadius(BaseCharacter character)
    {
        float radius = Mathf.Max(.05f, character.characterData.characterRadius);
        foreach (var body in character.GetComponentsInChildren<Collider2D>(true))
        {
            if (!body.enabled || body.isTrigger) continue;
            Vector3 scale = body.transform.lossyScale;
            if (body is CircleCollider2D circle)
                return Mathf.Max(radius, circle.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            if (body is BoxCollider2D box)
                return Mathf.Max(radius, .5f * Mathf.Max(box.size.x * Mathf.Abs(scale.x), box.size.y * Mathf.Abs(scale.y)));
            return Mathf.Max(radius, Mathf.Max(body.bounds.extents.x, body.bounds.extents.y));
        }
        return radius;
    }

    public static Vector2 BodyOffset(BaseCharacter character)
    {
        foreach (var body in character.GetComponentsInChildren<Collider2D>(true))
            if (body.enabled && !body.isTrigger)
                return (Vector2)(body.transform.TransformPoint(body.offset) - character.transform.position);
        return character.characterData.raycastOffset;
    }

    public static bool LeavingOverlap(RaycastHit2D hit, Vector2 start, Vector2 direction)
    {
        if (hit.distance > .001f || hit.collider == null) return false;
        Vector2 outward = start - hit.collider.ClosestPoint(start);
        if (outward.sqrMagnitude < .0001f) outward = start - (Vector2)hit.collider.bounds.center;
        return Vector2.Dot(direction, outward) > .001f;
    }

    internal static bool IsBakedMapContour(Collider2D collider)
    {
        return collider is CompositeCollider2D &&
            collider.GetComponentInParent<Door>() == null &&
            collider.GetComponentInParent<PushableObject>() == null &&
            (collider.attachedRigidbody == null || collider.attachedRigidbody.bodyType == RigidbodyType2D.Static);
    }

    // Comprueba un tramo del recorrido de Link con el tamaño real del aliado.
    public static bool CanWalkStraight(BaseCharacter character, Vector2 from, Vector2 to)
    {
        if (!NavMesh.SamplePosition(new Vector3(from.x, from.y, character.transform.position.z), out var a, .3f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(new Vector3(to.x, to.y, character.transform.position.z), out var b, .3f, NavMesh.AllAreas) ||
            Vector2.Distance(from, a.position) > .3f || Vector2.Distance(to, b.position) > .3f ||
            NavMesh.Raycast(a.position, b.position, out _, NavMesh.AllAreas)) return false;
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < .0001f) return true;
        Vector2 start = from + BodyOffset(character);
        foreach (var hit in Physics2D.CircleCastAll(start, BodyRadius(character), delta.normalized,
            delta.magnitude, character.characterData.obstacleLayer))
        {
            if (hit.collider == null || hit.collider.isTrigger ||
                hit.collider.GetComponentInParent<BaseCharacter>() != null ||
                hit.transform.IsChildOf(character.transform) || IsBakedMapContour(hit.collider) ||
                LeavingOverlap(hit, start, delta.normalized)) continue;
            return false;
        }
        return true;
    }

    // Una recuperación debe conservar la conexión y respetar puertas y cajas móviles.
    public static bool CanRecoverTo(BaseCharacter character, Vector3 target)
    {
        if (!NavMesh.SamplePosition(character.transform.position, out var start, .5f, NavMesh.AllAreas)) return false;
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(start.position, target, NavMesh.AllAreas, path) ||
            path.status != NavMeshPathStatus.PathComplete || path.corners.Length == 0 ||
            Vector2.Distance(path.corners[0], start.position) > .5f ||
            Vector2.Distance(path.corners[path.corners.Length - 1], target) > .5f) return false;
        if (Length(path) > Mathf.Max(8f, Vector2.Distance(start.position, target) * 2.5f + 4f)) return false;
        Vector2 offset = BodyOffset(character);
        float radius = BodyRadius(character);
        var corners = path.corners;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 delta = (Vector2)(corners[i] - corners[i - 1]);
            if (delta.sqrMagnitude < .0001f) continue;
            Vector2 origin = (Vector2)corners[i - 1] + offset;
            foreach (var hit in Physics2D.CircleCastAll(origin, radius, delta.normalized, delta.magnitude,
                character.characterData.obstacleLayer))
            {
                var collider = hit.collider;
                if (collider == null || collider.isTrigger || collider.GetComponentInParent<BaseCharacter>() != null ||
                    LeavingOverlap(hit, origin, delta.normalized)) continue;
                // Los contornos estáticos del mapa ya están representados en la malla.
                // Las puertas y cajas conservan su bloqueo aunque compartan capa con el mapa.
                if (IsBakedMapContour(collider)) continue;
                return false;
            }
        }
        return true;
    }

    public static bool TryPath(BaseCharacter character, Vector3 target, out NavMeshPath result)
    {
        result = null;
        var agent = character.agent;
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return false;
        var direct = new NavMeshPath();
        if (!agent.CalculatePath(target, direct) || direct.status != NavMeshPathStatus.PathComplete) return false;
        if (Clear(character, direct, out var obstacle)) { result = direct; return true; }

        // Busca un rodeo local alrededor de una caja o puerta si el espacio lo permite.
        Bounds bounds = obstacle.bounds;
        float padding = BodyRadius(character) + .2f;
        float best = float.PositiveInfinity;
        for (int ring = 1; ring <= 2; ring++)
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
        {
            if (x == 0 && y == 0) continue;
            var point = new Vector3(bounds.center.x + x * (bounds.extents.x + padding * ring),
                bounds.center.y + y * (bounds.extents.y + padding * ring), character.transform.position.z);
            if (!NavMesh.SamplePosition(point, out var hit, .25f, agent.areaMask) ||
                Vector2.Distance(point, hit.position) > .25f) continue;
            var first = new NavMeshPath();
            var second = new NavMeshPath();
            if (!agent.CalculatePath(hit.position, first) || first.status != NavMeshPathStatus.PathComplete ||
                !Clear(character, first, out _) ||
                !NavMesh.CalculatePath(hit.position, target, agent.areaMask, second) ||
                second.status != NavMeshPathStatus.PathComplete || !Clear(character, second, out _)) continue;
            float cost = Length(first) + Length(second);
            if (cost >= best) continue;
            best = cost;
            result = first;
        }
        return result != null;
    }

    public static bool Clear(BaseCharacter character, NavMeshPath path, out Collider2D obstacle)
        => Clear(character, path, character.characterData.obstacleLayer, out obstacle);

    private static bool Clear(BaseCharacter character, NavMeshPath path, LayerMask mask, out Collider2D obstacle)
    {
        obstacle = null;
        if (path == null) return false;
        Vector2 offset = BodyOffset(character);
        float radius = BodyRadius(character);
        Vector3[] corners = path.corners;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 delta = (Vector2)(corners[i] - corners[i - 1]);
            if (delta.sqrMagnitude < .0001f) continue;
            float nearest = float.PositiveInfinity;
            Vector2 start = (Vector2)corners[i - 1] + offset;
            foreach (var hit in Physics2D.CircleCastAll(start, radius,
                delta.normalized, delta.magnitude, mask))
            {
                if (hit.collider == null || hit.collider.isTrigger ||
                    hit.transform.IsChildOf(character.transform) ||
                    hit.collider.GetComponentInParent<BaseCharacter>() != null ||
                    IsBakedMapContour(hit.collider) || hit.distance >= nearest) continue;
                // Si apareció parcialmente contra una pared, permite salir de ella.
                if (LeavingOverlap(hit, start, delta.normalized)) continue;
                nearest = hit.distance;
                obstacle = hit.collider;
            }
            if (obstacle != null) return false;
        }
        return true;
    }

    private static float Length(NavMeshPath path)
    {
        float length = 0;
        var corners = path.corners;
        for (int i = 1; i < corners.Length; i++)
            length += Vector2.Distance(corners[i - 1], corners[i]);
        return length;
    }
}
