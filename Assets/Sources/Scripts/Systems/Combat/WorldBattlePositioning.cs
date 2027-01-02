using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

// Busca posiciones cercanas sobre el NavMesh y comprueba el espacio físico 2D.
public static class WorldBattlePositioning
{
    // Margen para el HUD y las barras sobre los personajes. El zoom se conserva.
    private const float FrameLeft = .04f, FrameRight = .96f;
    private const float FrameBottom = .25f, FrameTop = .82f;
    private const float VisibleBottom = .23f, VisibleTop = .90f;

    public struct Reservation
    {
        public BaseCharacter Actor;
        public Vector3 Position;
        public Reservation(BaseCharacter actor, Vector3 position) { Actor = actor; Position = position; }
    }

    public sealed class PlannedMove
    {
        public BaseCharacter Actor;
        public Vector3 Destination;
        public NavMeshPath Path;
        public List<Vector2> Waypoints;
    }

    public sealed class FormationPlan
    {
        public NavMeshPath PlayerPath;
        public readonly List<PlannedMove> Moves = new List<PlannedMove>();
    }

    private sealed class PrimaryPlan
    {
        public NavMeshPath PlayerPath, EnemyPath;
        public Vector3 PlayerPosition, EnemyPosition;
        public float Cost;
    }

    private sealed class MoveOption
    {
        public PlannedMove Move;
        public float Cost;
    }

    private sealed class FrameContext
    {
        public Camera Camera;
        public bool ClampToBox;
        public Bounds Box;

        public Vector3 Center(Vector3 center)
        {
            if (!ClampToBox) return center;
            float h = Camera.orthographicSize, w = h * Camera.aspect;
            if (Box.extents.x >= w)
                center.x = Mathf.Clamp(center.x, Box.min.x + w, Box.max.x - w);
            if (Box.extents.y >= h)
                center.y = Mathf.Clamp(center.y, Box.min.y + h, Box.max.y - h);
            return center;
        }
    }

    private sealed class SearchContext
    {
        public int DetourBudget = 8;
        public readonly Dictionary<BaseCharacter, List<Vector2>> Detours = new Dictionary<BaseCharacter, List<Vector2>>();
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
    private static readonly float[] Angles = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f, 150f, -150f, 180f };
    private static readonly Vector2[] CenterOffsets = { Vector2.zero, Vector2.left, Vector2.right,
        Vector2.up, Vector2.down, new Vector2(-1.5f, 1), new Vector2(1.5f, 1),
        new Vector2(-1.5f, -1), new Vector2(1.5f, -1) };

    private static List<PrimaryPlan> CollectPrimaryPlans(BaseCharacter player, BaseCharacter enemy, float spacing,
        LayerMask obstacles)
    {
        var plans = new List<PrimaryPlan>();
        if (enemy.agent == null || !enemy.agent.isActiveAndEnabled || !enemy.agent.isOnNavMesh || spacing <= 0f)
            return plans;

        Vector3 center = (player.transform.position + enemy.transform.position) * 0.5f;
        Vector2 axis = (Vector2)(player.transform.position - enemy.transform.position);
        axis = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector2.left;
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

            // Preferimos separación horizontal y movimientos cortos. En pasillos se admite
            // separación vertical si los sprites completos caben sin superponerse.
            float cost = Vector2.Distance(player.transform.position, pa.position) +
                Vector2.Distance(enemy.transform.position, pb.position) + (spacing - distance) * 5f +
                Mathf.Abs(direction.y) * 1.5f + offset.magnitude * .5f +
                ScreenOverflowCost(playerVisual, enemyVisual, (pa.position + pb.position) * .5f);
            plans.Add(new PrimaryPlan { PlayerPosition = pa.position, EnemyPosition = pb.position, Cost = cost });
        }
        plans.Sort((a, b) => a.Cost.CompareTo(b.Cost));
        return plans;
    }

    private static bool ValidatePrimaryPlan(PrimaryPlan plan, BaseCharacter player, BaseCharacter enemy, LayerMask obstacles)
    {
        if (plan.PlayerPath != null && plan.EnemyPath != null) return true;
        var path = new NavMeshPath();
        var enemyPath = new NavMeshPath();
        if (!NavMesh.CalculatePath(player.transform.position, plan.PlayerPosition, NavMesh.AllAreas, path) ||
            path.status != NavMeshPathStatus.PathComplete || !enemy.agent.CalculatePath(plan.EnemyPosition, enemyPath) ||
            enemyPath.status != NavMeshPathStatus.PathComplete) return false;
        Vector3[] pc = path.corners, ec = enemyPath.corners;
        if (!ValidEnds(pc, player.transform.position, plan.PlayerPosition) ||
            !ValidEnds(ec, enemy.transform.position, plan.EnemyPosition) ||
            !ClearRoute(pc, player, enemy, obstacles) ||
            !ClearRoute(ec, enemy, player, obstacles,
                useBakedContour: enemy.TryGetComponent<BattleForm>(out var form) && form.Active)) return false;
        if (Length(pc) > Mathf.Max(2f, Vector2.Distance(player.transform.position, plan.PlayerPosition) * 2f + 1f) ||
            Length(ec) > Mathf.Max(2f, Vector2.Distance(enemy.transform.position, plan.EnemyPosition) * 2f + 1f)) return false;
        plan.PlayerPath = path;
        plan.EnemyPath = enemyPath;
        return true;
    }

    // No mueve ningún objeto. Prueba distribuciones completas y conserva sus rutas antes de aceptarlas.
    public static bool TryPlanFormation(BaseCharacter player, BaseCharacter enemy,
        IReadOnlyList<BaseCharacter> players, IReadOnlyList<BaseCharacter> enemies, float spacing,
        LayerMask obstacles, Transform playerSlot, Transform enemySlot, out FormationPlan result, out string reason)
    {
        result = null;
        reason = "No hay cámara ortográfica disponible";
        FrameContext frame = CaptureFrame();
        if (frame == null) return false;
        if (player == null || enemy == null || spacing <= 0f) { reason = "Encuentro inválido"; return false; }

        var participants = new List<BaseCharacter>(enemies);
        participants.AddRange(players);
        var extras = new List<BaseCharacter>();
        for (int i = 1; i < enemies.Count; i++) extras.Add(enemies[i]);
        for (int i = 1; i < players.Count; i++) extras.Add(players[i]);
        foreach (var actor in participants)
            if (actor == null || !actor.gameObject.activeInHierarchy ||
                (actor != player && (actor.agent == null || !actor.agent.isActiveAndEnabled || !actor.agent.isOnNavMesh)))
            { reason = "Un participante no tiene agente disponible"; return false; }

        var primary = new List<PrimaryPlan>();
        if ((playerSlot != null || enemySlot != null) &&
            TryPlanAt(player, enemy, playerSlot != null ? playerSlot.position : player.transform.position,
                enemySlot != null ? enemySlot.position : enemy.transform.position, obstacles, out var fixedPath, out var fixedEnemy))
        {
            var enemyPath = new NavMeshPath();
            if (enemy.agent.CalculatePath(fixedEnemy, enemyPath) && enemyPath.status == NavMeshPathStatus.PathComplete)
                primary.Add(new PrimaryPlan { PlayerPath = fixedPath, EnemyPath = enemyPath,
                    PlayerPosition = fixedPath.corners[fixedPath.corners.Length - 1], EnemyPosition = fixedEnemy, Cost = -1f });
        }
        primary.AddRange(CollectPrimaryPlans(player, enemy, spacing, obstacles));
        var tried = new List<PrimaryPlan>();
        var search = new SearchContext();
        foreach (var pair in primary)
        {
            bool duplicate = false;
            foreach (var old in tried)
                if (Vector2.Distance(old.PlayerPosition, pair.PlayerPosition) < .6f &&
                    Vector2.Distance(old.EnemyPosition, pair.EnemyPosition) < .6f) { duplicate = true; break; }
            if (duplicate) continue;
            if (tried.Count >= 64) break;
            tried.Add(pair);
            var layout = new List<Reservation> { new Reservation(player, pair.PlayerPosition), new Reservation(enemy, pair.EnemyPosition) };
            if (!SpanCanFit(layout, frame) || !ValidatePrimaryPlan(pair, player, enemy, obstacles)) continue;
            var moves = new List<PlannedMove> { new PlannedMove { Actor = enemy, Destination = pair.EnemyPosition, Path = pair.EnemyPath } };
            int budget = 100;
            if (CompleteFormation(0, extras, participants, player, spacing, obstacles, frame, search, layout, moves, ref budget))
            {
                result = new FormationPlan { PlayerPath = pair.PlayerPath };
                result.Moves.AddRange(moves);
                reason = "Formación válida";
                return true;
            }
        }
        reason = primary.Count == 0 ? "No hay rutas válidas para Link y el enemigo principal" :
            "No se encontró una formación completa visible y transitable en la búsqueda local";
        return false;
    }

    private static bool CompleteFormation(int index, List<BaseCharacter> extras, List<BaseCharacter> participants,
        BaseCharacter player, float spacing, LayerMask obstacles, FrameContext frame, SearchContext search, List<Reservation> layout,
        List<PlannedMove> moves, ref int budget)
    {
        if (index == extras.Count) return FitsPredictedFrame(layout, frame);
        if (budget-- <= 0) return false;
        var actor = extras[index];
        var options = AdditionalOptions(actor, player, participants, spacing, obstacles, frame, search, layout);
        foreach (var option in options)
        {
            layout.Add(new Reservation(actor, option.Move.Destination));
            moves.Add(option.Move);
            if (CompleteFormation(index + 1, extras, participants, player, spacing, obstacles, frame, search, layout, moves, ref budget)) return true;
            moves.RemoveAt(moves.Count - 1);
            layout.RemoveAt(layout.Count - 1);
        }
        return false;
    }

    private static List<MoveOption> AdditionalOptions(BaseCharacter actor, BaseCharacter player,
        List<BaseCharacter> participants, float spacing, LayerMask obstacles, FrameContext frame, SearchContext search, List<Reservation> layout)
    {
        var options = new List<MoveOption>();
        var points = new List<Vector3>();
        var group = actor.GetComponentInParent<BattleEncounterGroup>();
        var slot = group != null ? group.PositionFor(actor) : null;
        if (slot != null) points.Add(slot.position);
        Vector3 anchor = layout[0].Position;
        Vector3 center = (layout[0].Position + layout[1].Position) * .5f;
        foreach (Vector3 origin in new[] { center, anchor })
        foreach (float radius in new[] { spacing * .4f, spacing * .65f, spacing, spacing * 1.5f, spacing * 2f })
        for (int angle = 0; angle < 360; angle += 30)
            points.Add(origin + Quaternion.Euler(0, 0, angle) * Vector3.right * radius);

        var shape = BattleApproachPlanner.CaptureLandingShape(actor);
        var testLayout = new List<Reservation>(layout);
        foreach (Vector3 point in points)
        {
            if (!NavMesh.SamplePosition(point, out var hit, .4f, NavMesh.AllAreas) || Vector2.Distance(point, hit.position) > .4f ||
                ConflictsWithReservations(actor, hit.position, layout) || !CanLandIgnoringParty(actor, hit.position, obstacles, shape, participants)) continue;
            bool duplicate = false;
            foreach (var old in options) if (Vector2.Distance(old.Move.Destination, hit.position) < .35f) { duplicate = true; break; }
            if (duplicate) continue;
            testLayout.Add(new Reservation(actor, hit.position));
            bool fits = SpanCanFit(testLayout, frame) &&
                (testLayout.Count < participants.Count || FitsPredictedFrame(testLayout, frame));
            testLayout.RemoveAt(testLayout.Count - 1);
            if (!fits) continue;
            var path = new NavMeshPath();
            if (!actor.agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete ||
                !ValidEnds(path.corners, actor.transform.position, hit.position)) continue;
            float length = Length(path.corners);
            if (length > Mathf.Max(2f, Vector2.Distance(actor.transform.position, hit.position) * 2f + 1f)) continue;
            float cost = length + .25f * Vector2.Distance(hit.position, center);
            if (slot != null && Vector2.Distance(point, slot.position) < .01f) cost -= 1000f;
            options.Add(new MoveOption { Move = new PlannedMove { Actor = actor, Destination = hit.position, Path = path }, Cost = cost });
        }
        options.Sort((a, b) => a.Cost.CompareTo(b.Cost));
        var reachable = new List<MoveOption>();
        foreach (var option in options)
        {
            var move = option.Move;
            if (ClearRoute(move.Path.corners, actor, player, obstacles, participants) &&
                RouteAvoidsLayout(move.Path.corners, actor, layout))
            {
                reachable.Add(option);
            }
            else
            {
                List<Vector2> detour = null;
                if (search.Detours.TryGetValue(actor, out var cached))
                    detour = ReuseDetour(actor, player, move.Destination, cached, obstacles, participants);
                if (detour == null && search.DetourBudget > 0)
                {
                    search.DetourBudget--;
                    if (BattleApproachPlanner.TryFormationDetour(actor, move.Destination, obstacles, out detour))
                        search.Detours[actor] = detour;
                }
                if (detour == null) continue;
                var corners = new Vector3[detour.Count];
                for (int i = 0; i < detour.Count; i++) corners[i] = new Vector3(detour[i].x, detour[i].y, actor.transform.position.z);
                if (!RouteAvoidsLayout(corners, actor, layout)) continue;
                move.Waypoints = detour;
                reachable.Add(option);
            }
            if (reachable.Count >= 16) break;
        }
        return reachable;
    }

    private static List<Vector2> ReuseDetour(BaseCharacter actor, BaseCharacter player, Vector3 destination,
        List<Vector2> cached, LayerMask obstacles, List<BaseCharacter> participants)
    {
        Vector2 offset = PartyNavigation.BodyOffset(actor);
        Vector2 goal = (Vector2)destination + offset;
        for (int i = cached.Count - 1; i >= 1; i--)
        {
            Vector2 start = cached[i] + offset;
            var from = new Vector3(start.x, start.y, actor.transform.position.z);
            var to = new Vector3(goal.x, goal.y, actor.transform.position.z);
            if (!NavMesh.SamplePosition(from, out var a, .15f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(to, out var b, .3f, NavMesh.AllAreas) ||
                NavMesh.Raycast(a.position, b.position, out _, NavMesh.AllAreas) ||
                !ClearRoute(new[] { (Vector3)cached[i], destination }, actor, player, obstacles, participants)) continue;
            var points = cached.GetRange(0, i + 1);
            if (Vector2.Distance(points[points.Count - 1], destination) > .01f) points.Add(destination);
            return points;
        }
        return null;
    }

    private static bool CanLandIgnoringParty(BaseCharacter actor, Vector2 position, LayerMask mask,
        BattleApproachPlanner.LandingShape shape, IReadOnlyList<BaseCharacter> party)
    {
        Vector2 center = position + shape.Offset;
        Collider2D[] hits = shape.Kind == 1 ? Physics2D.OverlapBoxAll(center, shape.Size, shape.Angle) :
            shape.Kind == 2 ? Physics2D.OverlapCapsuleAll(center, shape.Size, shape.CapsuleDirection, shape.Angle) :
            Physics2D.OverlapCircleAll(center, shape.Radius);
        foreach (var hit in hits)
        {
            if (hit.isTrigger) continue;
            var character = hit.GetComponentInParent<BaseCharacter>();
            if (character != null && (character == actor || ContainsActor(party, character))) continue;
            if (character != null || (mask.value & (1 << hit.gameObject.layer)) != 0) return false;
        }
        return true;
    }

    private static bool ContainsActor(IReadOnlyList<BaseCharacter> party, BaseCharacter actor)
    {
        if (party == null) return false;
        for (int i = 0; i < party.Count; i++) if (party[i] == actor) return true;
        return false;
    }

    private static bool RouteAvoidsLayout(Vector3[] corners, BaseCharacter actor, IReadOnlyList<Reservation> layout)
    {
        Vector2 offset = PartyNavigation.BodyOffset(actor);
        float radius = PartyNavigation.BodyRadius(actor);
        foreach (var entry in layout)
        {
            if (entry.Actor == null || entry.Actor == actor) continue;
            Vector2 center = (Vector2)entry.Position + PartyNavigation.BodyOffset(entry.Actor);
            float separation = radius + PartyNavigation.BodyRadius(entry.Actor);
            for (int i = 1; i < corners.Length; i++)
            {
                Vector2 a = (Vector2)corners[i - 1] + offset, b = (Vector2)corners[i] + offset;
                Vector2 delta = b - a;
                if (delta.sqrMagnitude < .0001f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(center - a, delta) / delta.sqrMagnitude);
                if (Vector2.Distance(a + delta * t, center) >= separation) continue;
                if (t <= .001f && Vector2.Dot(a - center, delta) > 0) continue;
                return false;
            }
        }
        return true;
    }

    private static Bounds VisualBoundsAt(BaseCharacter actor, Vector3 position)
    {
        var sprite = actor.GetComponentInChildren<SpriteRenderer>();
        if (sprite && actor.TryGetComponent<BattleForm>(out var form) &&
            form.TryGetFormationBounds(position, sprite, out var visible)) return visible;
        Bounds bounds = sprite != null ? sprite.bounds : new Bounds(actor.transform.position, Vector3.one);
        bounds.center += position - actor.transform.position;
        return bounds;
    }

    // CinemachineTargetGroup usa GroupCenter con el mismo radio para cada miembro.
    // Proyectamos los sprites respecto al centro que seguirá la cámara.
    private static bool FitsPredictedFrame(IReadOnlyList<Reservation> positions, FrameContext frame = null)
    {
        Camera camera = frame != null ? frame.Camera : Camera.main;
        if (camera == null || !camera.orthographic || positions == null || positions.Count == 0) return false;
        Bounds pivots = new Bounds(positions[0].Position, Vector3.zero);
        for (int i = 1; i < positions.Count; i++) pivots.Encapsulate(positions[i].Position);
        Vector3 center = pivots.center;
        if (frame != null) center = frame.Center(center);
        float halfHeight = camera.orthographicSize, halfWidth = halfHeight * camera.aspect;
        if (halfHeight <= 0 || halfWidth <= 0) return false;
        foreach (var entry in positions)
        {
            if (entry.Actor == null) return false;
            Bounds bounds = VisualBoundsAt(entry.Actor, entry.Position);
            Vector3 delta = bounds.center - center, ext = bounds.extents;
            Vector3 right = camera.transform.right, up = camera.transform.up;
            float x = .5f + Vector3.Dot(delta, right) / (2 * halfWidth);
            float y = .5f + Vector3.Dot(delta, up) / (2 * halfHeight);
            float rx = (Mathf.Abs(right.x) * ext.x + Mathf.Abs(right.y) * ext.y + Mathf.Abs(right.z) * ext.z) / (2 * halfWidth);
            float ry = (Mathf.Abs(up.x) * ext.x + Mathf.Abs(up.y) * ext.y + Mathf.Abs(up.z) * ext.z) / (2 * halfHeight);
            if (x - rx < FrameLeft || x + rx > FrameRight || y - ry < FrameBottom || y + ry > FrameTop) return false;
        }
        return true;
    }

    private static FrameContext CaptureFrame()
    {
        var camera = Camera.main;
        if (camera == null || !camera.orthographic) return null;
        var frame = new FrameContext { Camera = camera };
        foreach (var confiner in Object.FindObjectsByType<Unity.Cinemachine.CinemachineConfiner2D>(FindObjectsSortMode.None))
        {
            if (!confiner.isActiveAndEnabled || confiner.gameObject.scene != camera.gameObject.scene) continue;
            var box = confiner.BoundingShape2D as BoxCollider2D;
            if (box == null || Mathf.Abs(Mathf.DeltaAngle(box.transform.eulerAngles.z, 0)) > .01f ||
                Vector3.Dot(camera.transform.right, Vector3.right) < .999f ||
                Vector3.Dot(camera.transform.up, Vector3.up) < .999f) continue;
            frame.ClampToBox = true;
            frame.Box = box.bounds;
            break;
        }
        return frame;
    }

    private static bool SpanCanFit(IReadOnlyList<Reservation> layout, FrameContext frame)
    {
        Bounds bounds = VisualBoundsAt(layout[0].Actor, layout[0].Position);
        for (int i = 1; i < layout.Count; i++)
            bounds.Encapsulate(VisualBoundsAt(layout[i].Actor, layout[i].Position));
        float h = frame.Camera.orthographicSize, w = h * frame.Camera.aspect;
        Vector3 right = frame.Camera.transform.right, up = frame.Camera.transform.up, size = bounds.size;
        float width = Mathf.Abs(right.x) * size.x + Mathf.Abs(right.y) * size.y + Mathf.Abs(right.z) * size.z;
        float height = Mathf.Abs(up.x) * size.x + Mathf.Abs(up.y) * size.y + Mathf.Abs(up.z) * size.z;
        return width <= 2 * w * (FrameRight - FrameLeft) && height <= 2 * h * (FrameTop - FrameBottom);
    }

    // Comprobación final con la cámara real, incluido el efecto del Confiner.
    public static bool IsGroupVisible(IReadOnlyList<BaseCharacter> players, IReadOnlyList<BaseCharacter> enemies)
    {
        Camera camera = Camera.main;
        if (camera == null) return false;
        foreach (var party in new[] { players, enemies })
        foreach (var actor in party)
        {
            if (actor == null || !actor.gameObject.activeInHierarchy) return false;
            Bounds bounds = VisualBoundsAt(actor, actor.transform.position);
            Vector3 a = camera.WorldToViewportPoint(bounds.min), b = camera.WorldToViewportPoint(bounds.max);
            // El plan usa márgenes más amplios que la verificación para absorber pequeñas desviaciones del agente.
            if (a.z <= 0 || b.z <= 0 || Mathf.Min(a.x, b.x) < FrameLeft || Mathf.Max(a.x, b.x) > FrameRight ||
                Mathf.Min(a.y, b.y) < VisibleBottom || Mathf.Max(a.y, b.y) > VisibleTop) return false;
        }
        return true;
    }

    public static string DescribeFrame(IReadOnlyList<BaseCharacter> players, IReadOnlyList<BaseCharacter> enemies)
    {
        var camera = Camera.main;
        if (camera == null) return "Sin cámara principal";
        var text = new System.Text.StringBuilder("Cámara " + camera.transform.position);
        foreach (var party in new[] { players, enemies })
        foreach (var actor in party)
        {
            if (actor == null) continue;
            Bounds bounds = VisualBoundsAt(actor, actor.transform.position);
            text.Append(" | " + actor.name + " " + camera.WorldToViewportPoint(bounds.min) +
                " a " + camera.WorldToViewportPoint(bounds.max));
        }
        return text.ToString();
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

    private static bool ClearRoute(Vector3[] corners, BaseCharacter actor, BaseCharacter other, LayerMask mask,
        IReadOnlyList<BaseCharacter> movingParty = null, bool useBakedContour = false)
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
            {
                // La ruta completa del agente ya respeta el contorno horneado, incluso
                // cuando varios segmentos rozan una esquina. Exigir espacio al aterrizar.
                if (useBakedContour && PartyNavigation.IsBakedMapContour(hit.collider))
                {
                    Vector2 end = (Vector2)corners[corners.Length - 1] + offset;
                    if (Vector2.Distance(end, hit.collider.ClosestPoint(end)) >= radius) continue;
                }
                if (!hit.collider.isTrigger && !hit.transform.IsChildOf(actor.transform) && !hit.transform.IsChildOf(other.transform) &&
                    !ContainsActor(movingParty, hit.collider.GetComponentInParent<BaseCharacter>()) &&
                    !PartyNavigation.LeavingOverlap(hit, (Vector2)corners[i - 1] + offset, delta.normalized))
                    return false;
            }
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
