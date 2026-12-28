using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Mantiene las representaciones del grupo en el mapa activo.
public class PartyWorld : MonoBehaviour
{
    private static PartyWorld instance;
    private readonly Dictionary<PartyRoster.Member, BaseCharacter> characters =
        new Dictionary<PartyRoster.Member, BaseCharacter>();
    private readonly List<Vector2> trail = new List<Vector2>();
    private readonly List<PartyRoster.Member> remove = new List<PartyRoster.Member>();
    private int readyFrame;
    private float nextSync;
    private bool wasInBattle;
    private Vector2 heading = Vector2.right;
    private static readonly float[] TrailOffsets = { 0f, .25f, -.25f, .5f, -.5f, .8f, -.8f };
    private static readonly float[] FormationAngles = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f };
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
        trail.Clear();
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
        trail.Clear();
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
        trail.Clear();
        if (BaseCharacter.PlayerInstance != null)
            trail.Add(BaseCharacter.PlayerInstance.transform.position);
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
        Vector2 position = player.transform.position;
        if (trail.Count == 0) ResetTrail();
        else if (Vector2.Distance(trail[0], position) > 4f) HandleLeaderWarp();
        else if (Vector2.Distance(trail[0], position) >= .15f)
        {
            heading = (position - trail[0]).normalized;
            trail.Insert(0, position);
            if (trail.Count > 160) trail.RemoveAt(trail.Count - 1);
        }
        if (Time.time < nextSync) return;
        nextSync = Time.time + .3f;
        EnsureMembers();
        foreach (var pair in characters)
            if (pair.Value != null) pair.Key.SaveResources(pair.Value);
    }

    public bool TryTrailPoint(float distance, out Vector2 point)
    {
        point = default;
        var player = BaseCharacter.PlayerInstance;
        if (player == null || trail.Count == 0) return false;
        Vector2 previous = player.transform.position;
        foreach (var sample in trail)
        {
            float length = Vector2.Distance(previous, sample);
            if (length >= distance && length > .0001f)
            {
                point = Vector2.Lerp(previous, sample, distance / length);
                return true;
            }
            distance -= length;
            previous = sample;
        }
        return false;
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

    // Si el punto ideal cae fuera de la malla, prueba otros puntos de la misma fila.
    public bool TryFollowPoint(BaseCharacter follower, float distance, float separation, out Vector3 target)
    {
        target = follower.transform.position;
        foreach (float offset in TrailOffsets)
        {
            float along = distance + offset;
            if (along < separation || !TryTrailPoint(along, out var point) ||
                !NavMesh.SamplePosition(point, out var hit, .35f, NavMesh.AllAreas) ||
                Vector2.Distance(point, hit.position) > .35f || !PositionClear(follower, hit.position, separation)) continue;
            target = hit.position;
            return true;
        }
        // Link puede caminar pegado a un muro. Busca un punto cercano con espacio para el cuerpo del aliado.
        if (TryTrailPoint(distance, out var ideal))
        {
            for (int ring = 1; ring <= 4; ring++)
            for (int angle = 0; angle < 360; angle += 45)
            {
                Vector2 nearby = ideal + (Vector2)(Quaternion.Euler(0, 0, angle) * Vector3.right * (.2f * ring));
                if (!NavMesh.SamplePosition(nearby, out var hit, .2f, NavMesh.AllAreas) ||
                    Vector2.Distance(nearby, hit.position) > .2f || !PositionClear(follower, hit.position, separation)) continue;
                target = hit.position;
                return true;
            }
        }
        // Tras un combate puede faltar recorrido registrado. Reagrupa detrás del líder.
        if (!TryTrailPoint(distance, out _))
            return TryFormationPoint(follower, distance, separation, out target);
        return false;
    }

    private bool TryFormationPoint(BaseCharacter follower, float distance, float separation, out Vector3 target)
    {
        target = follower.transform.position;
        var player = BaseCharacter.PlayerInstance;
        if (player == null) return false;
        foreach (float angle in FormationAngles)
        {
            Vector2 direction = (Vector2)(Quaternion.Euler(0, 0, angle) * -heading);
            Vector3 point = player.transform.position + (Vector3)(direction * distance);
            if (!NavMesh.SamplePosition(point, out var hit, .35f, NavMesh.AllAreas) ||
                Vector2.Distance(point, hit.position) > .35f || !PositionClear(follower, hit.position, separation)) continue;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(player.transform.position, hit.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete || path.corners.Length == 0) continue;
            float length = 0;
            for (int i = 1; i < path.corners.Length; i++)
                length += Vector2.Distance(path.corners[i - 1], path.corners[i]);
            if (length > distance * 1.8f + .5f) continue;
            target = hit.position;
            return true;
        }
        return false;
    }

    public bool TryRecoveryPoint(BaseCharacter follower, float distance, float separation, bool warped, out Vector3 target)
    {
        target = follower.transform.position;
        var player = BaseCharacter.PlayerInstance;
        if (player == null) return false;
        var camera = Camera.main;
        if (!warped && (camera == null || InView(camera, follower.transform.position))) return false;
        float best = float.PositiveInfinity;
        bool found = false;
        bool hasTrail = TryTrailPoint(distance, out var trailPoint);
        for (int ring = 0; ring < 3; ring++)
        for (int i = 0; i < 16; i++)
        {
            float radius = Mathf.Max(separation + .2f, distance + ring * .6f);
            Vector3 point = player.transform.position +
                Quaternion.Euler(0, 0, 180 + i * 22.5f) * Vector3.right * radius;
            if (!NavMesh.SamplePosition(point, out var hit, .4f, NavMesh.AllAreas) ||
                Vector2.Distance(point, hit.position) > .4f || !PositionClear(follower, hit.position, separation)) continue;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(player.transform.position, hit.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete || path.corners.Length == 0 ||
                Vector2.Distance(path.corners[0], player.transform.position) > .5f ||
                Vector2.Distance(path.corners[path.corners.Length - 1], hit.position) > .5f) continue;
            float cost = hasTrail ? Vector2.Distance(hit.position, trailPoint) :
                ring + i * .02f;
            if (!warped && InView(camera, hit.position)) cost += 100;
            if (cost >= best) continue;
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
