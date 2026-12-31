using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Mantiene las representaciones del grupo en el mapa activo.
[DefaultExecutionOrder(-100)]
public class PartyWorld : MonoBehaviour
{
    private static PartyWorld instance;
    private readonly Dictionary<PartyRoster.Member, BaseCharacter> characters =
        new Dictionary<PartyRoster.Member, BaseCharacter>();
    private struct RoutePoint
    {
        public Vector2 Position;
        public double Distance;
    }
    private const int RouteCapacity = 16384;
    private readonly RoutePoint[] route = new RoutePoint[RouteCapacity];
    private int routeHead, routeCount;
    public int RouteGeneration { get; private set; }
    public double RouteDistance => routeCount == 0 ? 0 : RouteAt(routeCount - 1).Distance;
    public double RouteStart => routeCount == 0 ? 0 : RouteAt(0).Distance;
    private readonly List<PartyRoster.Member> remove = new List<PartyRoster.Member>();
    private int readyFrame;
    private float nextSync;
    private bool wasInBattle;
    private Vector2 heading = Vector2.right;
    public static PartyWorld Current => instance;

    public static PartyWorld Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("Party World");
        instance = go.AddComponent<PartyWorld>();
        DontDestroyOnLoad(go);
        return instance;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        readyFrame = Time.frameCount + 2;
    }

    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        readyFrame = Time.frameCount + 2;
        ClearMovementHistory();
        nextSync = 0;
    }

    // Guarda antes de descargar el mapa, incluso si el último ciclo de sincronización fue reciente.
    public void PrepareForSceneChange()
    {
        foreach (var pair in characters)
            if (pair.Value != null) pair.Key.SaveResources(pair.Value);
    }
    public void ResetForLoad()
    {
        var old = new List<BaseCharacter>(characters.Values);
        characters.Clear();
        ClearMovementHistory();
        foreach (var character in old) if (character != null) Destroy(character.gameObject);
        nextSync = 0;
        wasInBattle = false;
    }

    public void SaveCharacterResources(BaseCharacter character)
    {
        if (character == null) return;
        foreach (var pair in characters)
            if (pair.Value == character) { pair.Key.SaveResources(character); return; }
    }
    public void ResetTrail()
    {
        ClearMovementHistory();
        var player = BaseCharacter.PlayerInstance;
        if (player != null) AppendRoute(player.rb != null ? player.rb.position : (Vector2)player.transform.position);
    }

    private void ClearMovementHistory()
    {
        routeHead = 0;
        routeCount = 0;
        RouteGeneration++;
    }

    private RoutePoint RouteAt(int index) => route[(routeHead - routeCount + index + RouteCapacity) % RouteCapacity];

    private void AppendRoute(Vector2 position)
    {
        double distance = 0;
        if (routeCount > 0)
        {
            var last = RouteAt(routeCount - 1);
            float length = Vector2.Distance(last.Position, position);
            if (length < .005f) return;
            distance = last.Distance + length;
        }
        route[routeHead] = new RoutePoint { Position = position, Distance = distance };
        routeHead = (routeHead + 1) % RouteCapacity;
        if (routeCount < RouteCapacity) routeCount++;
    }

    private void FixedUpdate()
    {
        var player = BaseCharacter.PlayerInstance;
        if (SaveService.IsLoading || player == null || player.characterState != CharacterState.Exploration ||
            Time.frameCount < readyFrame) return;
        Vector2 position = player.rb != null ? player.rb.position : (Vector2)player.transform.position;
        if (routeCount > 0)
        {
            Vector2 delta = position - RouteAt(routeCount - 1).Position;
            if (delta.magnitude > 4f) { HandleLeaderWarp(); return; }
            if (delta.sqrMagnitude > .000001f) heading = delta.normalized;
        }
        AppendRoute(position);
    }

    // La distancia acumulada permite interpolar la misma curva a velocidad uniforme.
    public bool TryRoutePosition(double distance, out Vector2 position)
    {
        position = default;
        if (routeCount == 0 || distance < RouteStart || distance > RouteDistance) return false;
        int lo = 0, hi = routeCount - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (RouteAt(mid).Distance < distance) lo = mid + 1;
            else hi = mid;
        }
        var b = RouteAt(lo);
        if (lo == 0) { position = b.Position; return true; }
        var a = RouteAt(lo - 1);
        float t = (float)((distance - a.Distance) / (b.Distance - a.Distance));
        position = Vector2.Lerp(a.Position, b.Position, t);
        return true;
    }

    // Solo se usa al incorporarse o al reconstruir la fila.
    public bool TryNearestRouteDistance(Vector2 position, double end, out double distance)
    {
        distance = RouteStart;
        if (routeCount == 0) return false;
        float best = float.PositiveInfinity;
        var a = RouteAt(0);
        for (int i = 0; i < routeCount; i++)
        {
            var b = RouteAt(i);
            if (b.Distance > end) break;
            Vector2 segment = b.Position - a.Position;
            float t = segment.sqrMagnitude > .000001f
                ? Mathf.Clamp01(Vector2.Dot(position - a.Position, segment) / segment.sqrMagnitude) : 0f;
            Vector2 point = a.Position + segment * t;
            float d = (point - position).sqrMagnitude;
            if (d < best)
            {
                best = d;
                distance = a.Distance + (b.Distance - a.Distance) * t;
            }
            a = b;
        }
        return !float.IsPositiveInfinity(best);
    }

    public void ResumeAfterBattle()
    {
        SeedPartyRoute();
        wasInBattle = false;
        nextSync = 0;
        foreach (var character in characters.Values)
        {
            if (character == null || !character.gameObject.activeInHierarchy) continue;
            character.GetComponent<PartyFollower>()?.ResumeFollowing();
        }
    }

    private void SeedPartyRoute()
    {
        ClearMovementHistory();
        // La formación actual sirve de inicio antes de registrar nuevos pasos.
        for (int i = PartyRoster.Members.Count - 1; i >= 0; i--)
            if (characters.TryGetValue(PartyRoster.Members[i], out var member) && member != null)
                AppendRoute(member.rb != null ? member.rb.position : (Vector2)member.transform.position);
        var player = BaseCharacter.PlayerInstance;
        if (player != null) AppendRoute(player.rb != null ? player.rb.position : (Vector2)player.transform.position);
    }
    // Los teletransportes del líder requieren reconstruir la formación en el destino.
    public void HandleLeaderWarp()
    {
        ResetTrail();
        foreach (var character in characters.Values)
            if (character != null && character.characterState == CharacterState.Exploration)
                character.GetComponent<PartyFollower>()?.RecoverNearLeader(true);
    }

    public bool TryGetCharacter(PartyRoster.Member member, out BaseCharacter character)
    {
        return characters.TryGetValue(member, out character) && character != null;
    }

    // Se usa también al entrar en combate, antes de suspender el seguimiento.
    public void EnsureMembers(IReadOnlyList<BaseCharacter> extraOccupied = null, LayerMask obstacles = default)
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null || player.characterData == null ||
            player.characterState != CharacterState.Exploration || Time.frameCount < readyFrame) return;
        var scene = SceneManager.GetActiveScene();
        remove.Clear();
        foreach (var pair in characters)
        {
            if (pair.Value == null || !PartyRoster.Members.Contains(pair.Key) || pair.Value.gameObject.scene != scene)
            {
                if (pair.Value != null) Destroy(pair.Value.gameObject);
                remove.Add(pair.Key);
            }
        }
        foreach (var member in remove) characters.Remove(member);
        var occupied = new List<BaseCharacter> { player };
        if (extraOccupied != null) foreach (var other in extraOccupied) if (other != null) occupied.Add(other);
        foreach (var pair in characters) if (pair.Value != null) occupied.Add(pair.Value);
        int index = 0;
        bool added = false;
        foreach (var member in PartyRoster.Members)
        {
            index++;
            if (member.Prefab == null || TryGetCharacter(member, out _)) continue;
            if (!WorldBattlePositioning.TryCompanionSpawn(player, member.Prefab, occupied,
                1.4f, obstacles | player.characterData.obstacleLayer, out var position)) continue;
            var character = Instantiate(member.Prefab, position, Quaternion.identity);
            character.gameObject.SetActive(true);
            character.InitializePartyCompanion(member.Health, member.Mana);
            member.RestoreResources(character);
            var follower = character.GetComponent<PartyFollower>();
            if (follower == null) follower = character.gameObject.AddComponent<PartyFollower>();
            follower.Configure(this, index * 1.4f);
            characters.Add(member, character);
            occupied.Add(character);
            added = true;
        }
        if (added && RouteDistance < .1) SeedPartyRoute();
    }

    private void Update()
    {
        if (SaveService.IsLoading) return;
        var player = BaseCharacter.PlayerInstance;
        if (player == null || player.characterData == null || Time.frameCount < readyFrame) return;
        if (player.characterState != CharacterState.Exploration)
        {
            wasInBattle = true;
            return;
        }
        if (wasInBattle) { wasInBattle = false; ResetTrail(); }
        if (Time.time < nextSync) return;
        nextSync = Time.time + .3f;
        EnsureMembers();
        foreach (var pair in characters)
            if (pair.Value != null) pair.Key.SaveResources(pair.Value);
    }

    public bool HasCharacterSpace(BaseCharacter follower, Vector2 point, float separation)
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null) return false;
        float radius = Mathf.Max(.05f, follower.characterData.characterRadius);
        float playerRadius = Mathf.Max(.05f, player.characterData.characterRadius);
        if (Vector2.Distance(point, player.transform.position) < Mathf.Max(separation, radius + playerRadius + .05f))
            return false;
        foreach (var other in characters.Values)
        {
            if (other == null || other == follower || !other.gameObject.activeInHierarchy) continue;
            float otherRadius = Mathf.Max(.05f, other.characterData.characterRadius);
            if (Vector2.Distance(point, other.transform.position) < Mathf.Max(separation, radius + otherRadius + .05f))
                return false;
        }
        return true;
    }

    public bool PositionClear(BaseCharacter follower, Vector2 point, float separation)
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null) return false;
        float radius = PartyNavigation.BodyRadius(follower);
        float playerGap = Mathf.Max(separation, radius + PartyNavigation.BodyRadius(player) + .05f);
        if (Vector2.Distance(point, player.transform.position) < playerGap) return false;
        foreach (var other in characters.Values)
            if (other != null && other != follower && other.gameObject.activeInHierarchy &&
                Vector2.Distance(point, other.transform.position) <
                Mathf.Max(separation, radius + PartyNavigation.BodyRadius(other) + .05f)) return false;
        Vector2 bodyPoint = point + PartyNavigation.BodyOffset(follower);
        foreach (var hit in Physics2D.OverlapCircleAll(bodyPoint, radius, follower.characterData.obstacleLayer))
            if (!hit.isTrigger && !hit.transform.IsChildOf(follower.transform) &&
                !hit.transform.IsChildOf(player.transform)) return false;
        foreach (var hit in Physics2D.OverlapCircleAll(point, radius + separation))
        {
            if (hit.isTrigger) continue;
            var other = hit.GetComponentInParent<BaseCharacter>();
            if (other == null || other == follower || other == player || other.characterData == null) continue;
            float clearance = Mathf.Max(separation, radius + other.characterData.characterRadius + .1f);
            if (Vector2.Distance(point, other.transform.position) < clearance) return false;
        }
        return true;
    }

    public bool TryRecoveryPoint(BaseCharacter follower, float distance, float separation, bool warped, out Vector3 target,
        bool allowVisible = false)
    {
        target = follower.transform.position;
        var player = BaseCharacter.PlayerInstance;
        if (player == null) return false;
        var camera = Camera.main;
        if (!warped && !allowVisible && (camera == null || InView(camera, follower.transform.position))) return false;
        float best = float.PositiveInfinity;
        bool found = false;

        for (int ring = 0; ring < 3; ring++)
        for (int i = 0; i < 16; i++)
        {
            float radius = Mathf.Max(separation + .2f, distance + ring * .6f);
            Vector3 point = player.transform.position +
                (Vector3)(Quaternion.Euler(0, 0, i * 22.5f) * -heading * radius);
            if (!NavMesh.SamplePosition(point, out var hit, .4f, NavMesh.AllAreas) ||
                Vector2.Distance(point, hit.position) > .4f || !PositionClear(follower, hit.position, separation)) continue;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(player.transform.position, hit.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete || path.corners.Length == 0 ||
                Vector2.Distance(path.corners[0], player.transform.position) > .5f ||
                Vector2.Distance(path.corners[path.corners.Length - 1], hit.position) > .5f) continue;
            float cost = Vector2.Distance(hit.position, (Vector2)player.transform.position - heading * distance);
            if (!warped && InView(camera, hit.position)) cost += 100;
            if (cost >= best) continue;
            if (!warped && !PartyNavigation.CanRecoverTo(follower, hit.position)) continue;
            best = cost;
            target = hit.position;
            found = true;
        }
        return found;
    }

    public static bool InView(Camera camera, Vector3 position)
    {
        if (camera == null) return true;
        var p = camera.WorldToViewportPoint(position);
        const float margin = .1f;
        return p.z > 0 && p.x >= -margin && p.x <= 1 + margin && p.y >= -margin && p.y <= 1 + margin;
    }
}
