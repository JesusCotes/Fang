using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Mantiene las representaciones del grupo en el mapa activo.
[DefaultExecutionOrder(-100)]
public class PartyWorld : MonoBehaviour
{
    [Header("Formación del grupo")]
    [SerializeField, Min(.3f), Tooltip("Separación objetivo por aliado, en unidades de Unity.")]
    private float followSpacing = 1.4f;
    [SerializeField, Min(0f), Tooltip("Retraso por aliado en segundos de movimiento del líder.")]
    private float followDelay = 1.5f;
    [SerializeField, Min(.3f), Tooltip("Espacio mínimo de seguridad al buscar un anclaje.")]
    private float minimumSeparation = .7f;
    [SerializeField, Min(2f), Tooltip("Distancia máxima para acercarse mientras Link mueve una caja.")]
    private float boxWaitDistance = 8f;
    [SerializeField, Min(.5f), Tooltip("Distancia objetivo al acercarse durante el movimiento de una caja.")]
    private float boxReturnDistance = 2f;

    public float FollowSpacing => followSpacing;
    public float FollowDelay => followDelay;
    public float MinimumSeparation => minimumSeparation;
    public float BoxWaitDistance => boxWaitDistance;
    public float BoxReturnDistance => Mathf.Clamp(boxReturnDistance, .5f, Mathf.Max(.5f, boxWaitDistance - .5f));

    private static PartyWorld instance;
    private readonly Dictionary<PartyRoster.Member, BaseCharacter> characters =
        new Dictionary<PartyRoster.Member, BaseCharacter>();
    private struct MovementSample
    {
        public double Time;
        public Vector2 Position;
    }
    private const int HistoryCapacity = 8192;
    private readonly MovementSample[] history = new MovementSample[HistoryCapacity];
    private int historyHead, historyCount;
    private double movementTime;
    public double MovementTime => movementTime;
    public int HistoryGeneration { get; private set; }
    private bool leaderGrabbing;
    private Vector2 grabStart;
    public bool LeaderGrabbing => leaderGrabbing;
    private readonly List<PartyRoster.Member> remove = new List<PartyRoster.Member>();
    private int readyFrame;
    private float nextSync;
    private bool wasInBattle;
    private Vector2 heading = Vector2.right;
    public static PartyWorld Current => instance;

    public static PartyWorld Ensure()
    {
        if (instance != null) return instance;
        var prefab = Resources.Load<GameObject>("Managers/PartyWorld");
        if (prefab != null && prefab.GetComponent<PartyWorld>() != null)
            return Instantiate(prefab).GetComponent<PartyWorld>();
        var go = new GameObject("Party World");
        instance = go.AddComponent<PartyWorld>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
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
        if (player != null) RecordMovement(player.rb != null ? player.rb.position : (Vector2)player.transform.position, 0);
    }

    private void ClearMovementHistory()
    {
        historyHead = 0;
        historyCount = 0;
        movementTime = 0;
        HistoryGeneration++;
        leaderGrabbing = false;
    }

    public void BeginLeaderGrab()
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null || leaderGrabbing) return;
        grabStart = player.rb != null ? player.rb.position : (Vector2)player.transform.position;
        leaderGrabbing = true;
    }

    public void EndLeaderGrab()
    {
        if (!leaderGrabbing) return;
        leaderGrabbing = false;
        HistoryGeneration++;
        var player = BaseCharacter.PlayerInstance;
        if (player == null) return;
        Vector2 end = player.rb != null ? player.rb.position : (Vector2)player.transform.position;
        double now = movementTime;
        // Si Link volvió sobre sus pasos, elimina ese tramo de ida y vuelta.
        float searched = 0f;
        for (int i = 1; i < historyCount && searched < 8f; i++)
        {
            var newer = HistoryBack(i - 1);
            var older = HistoryBack(i);
            Vector2 segment = newer.Position - older.Position;
            float length = segment.magnitude;
            searched += length;
            float t = length > .0001f ? Mathf.Clamp01(Vector2.Dot(end - older.Position, segment) / segment.sqrMagnitude) : 0f;
            Vector2 point = older.Position + segment * t;
            if (Vector2.Distance(end, point) > .12f) continue;
            historyHead = (historyHead - i + HistoryCapacity) % HistoryCapacity;
            historyCount -= i;
            double pointTime = older.Time + (newer.Time - older.Time) * t;
            if (pointTime > older.Time + .0001) RecordMovement(point, pointTime);
            movementTime = pointTime;
            if (Vector2.Distance(HistoryBack(0).Position, end) > .005f)
            {
                movementTime += Vector2.Distance(HistoryBack(0).Position, end) / Mathf.Max(.1f, player.characterData.walkSpeed);
                RecordMovement(end, movementTime);
            }
            return;
        }
        // Un agarre sin retroceso conserva únicamente su desplazamiento neto.
        if (historyCount == 0) RecordMovement(grabStart, now);
        else
        {
            var last = HistoryBack(0);
            if (Vector2.Distance(last.Position, grabStart) > .005f)
                RecordMovement(grabStart, now);
        }
        float net = Vector2.Distance(grabStart, end);
        if (net > .005f)
        {
            movementTime += net / Mathf.Max(.1f, player.characterData.walkSpeed);
            RecordMovement(end, movementTime);
        }
    }

    private MovementSample HistoryBack(int offset) =>
        history[(historyHead - 1 - offset + HistoryCapacity) % HistoryCapacity];

    private void RecordMovement(Vector2 position, double time)
    {
        history[historyHead] = new MovementSample { Position = position, Time = time };
        historyHead = (historyHead + 1) % HistoryCapacity;
        if (historyCount < HistoryCapacity) historyCount++;
    }

    private void FixedUpdate()
    {
        var player = BaseCharacter.PlayerInstance;
        if (SaveService.IsLoading || player == null || player.characterState != CharacterState.Exploration ||
            Time.frameCount < readyFrame || leaderGrabbing) return;
        Vector2 position = player.rb != null ? player.rb.position : (Vector2)player.transform.position;
        if (historyCount > 0)
        {
            var last = HistoryBack(0);
            Vector2 delta = position - last.Position;
            if (delta.magnitude > 4f) { HandleLeaderWarp(); return; }
            if (delta.sqrMagnitude <= .000001f) return;
            movementTime += Time.fixedDeltaTime;
            heading = delta.normalized;
        }
        RecordMovement(position, movementTime);
    }

    public bool TryReplayTime(float delay, float separation, out double time)
    {
        time = 0;
        if (historyCount < 2) return false;
        var newest = HistoryBack(0);
        double delayed = movementTime - delay;
        float length = 0;
        var newer = newest;
        for (int i = 1; i < historyCount; i++)
        {
            var older = HistoryBack(i);
            float segment = Vector2.Distance(newer.Position, older.Position);
            if (segment > .0001f && length + segment >= separation)
            {
                float fraction = (separation - length) / segment;
                double spacingTime = newer.Time + (older.Time - newer.Time) * fraction;
                time = System.Math.Min(delayed, spacingTime);
                return time >= HistoryBack(historyCount - 1).Time;
            }
            length += segment;
            newer = older;
        }
        return false;
    }

    public double OldestMovementTime => historyCount > 0 ? HistoryBack(historyCount - 1).Time : 0;
    public bool HistoryReady(float delay) =>
        historyCount > 0 && movementTime - OldestMovementTime >= delay;

    public bool TrySampleMovement(double time, out Vector2 position)
    {
        position = default;
        if (historyCount == 0) return false;
        var newer = HistoryBack(0);
        if (time >= newer.Time) { position = newer.Position; return true; }
        for (int i = 1; i < historyCount; i++)
        {
            var older = HistoryBack(i);
            if (time >= older.Time)
            {
                float t = (float)((time - older.Time) / (newer.Time - older.Time));
                position = Vector2.Lerp(older.Position, newer.Position, t);
                return true;
            }
            newer = older;
        }
        return false;
    }

    // Busca una unión accesible con la ruta registrada, solo al recuperar el seguimiento.
    public bool TryFindJoinTime(Vector2 position, double latest, System.Func<Vector2, bool> reachable, out double time)
    {
        time = 0;
        float best = float.PositiveInfinity;
        for (int i = 0; i < historyCount; i++)
        {
            var sample = HistoryBack(i);
            if (sample.Time > latest) continue;
            float d = (sample.Position - position).sqrMagnitude;
            if (d >= best || !reachable(sample.Position)) continue;
            best = d;
            time = sample.Time;
        }
        return !float.IsPositiveInfinity(best);
    }

    public void DrawMovementHistory(double playedTime)
    {
        int first = Mathf.Max(0, historyCount - 1024);
        if (historyCount < 2) return;
        var previous = HistoryBack(historyCount - 1 - first);
        for (int i = first + 1; i < historyCount; i++)
        {
            var sample = HistoryBack(historyCount - 1 - i);
            Gizmos.color = sample.Time <= playedTime ? Color.green : Color.cyan;
            Gizmos.DrawLine(previous.Position, sample.Position);
            Gizmos.DrawSphere(sample.Position, .025f);
            previous = sample;
        }
    }

    public void ResumeAfterBattle()
    {
        ResetTrail();
        wasInBattle = false;
        nextSync = 0;
        foreach (var character in characters.Values)
        {
            if (character == null || !character.gameObject.activeInHierarchy) continue;
            character.GetComponent<PartyFollower>()?.ResumeFollowing();
        }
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

        foreach (var member in PartyRoster.Members)
        {
            index++;
            if (member.Prefab == null || TryGetCharacter(member, out _)) continue;
            if (!WorldBattlePositioning.TryCompanionSpawn(player, member.Prefab, occupied,
                FollowSpacing, obstacles | player.characterData.obstacleLayer, out var position)) continue;
            var character = Instantiate(member.Prefab, position, Quaternion.identity);
            character.gameObject.SetActive(true);
            character.InitializePartyCompanion(member.Health, member.Mana);
            member.RestoreResources(character);
            var follower = character.GetComponent<PartyFollower>();
            if (follower == null) follower = character.gameObject.AddComponent<PartyFollower>();
            follower.Configure(this, index);
            characters.Add(member, character);
            occupied.Add(character);

        }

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
