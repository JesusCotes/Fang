using UnityEngine;
using UnityEngine.AI;

// Reproduce el movimiento de Link con retraso durante la exploración.
public class PartyFollower : MonoBehaviour
{
    [Header("Seguimiento")]
    [SerializeField, Min(.3f)] private float spacingPerMember = 1.4f;
    [SerializeField, Min(.3f)] private float minimumSeparation = .7f;

    private BaseCharacter character;
    private PartyWorld party;
    private float distance;
    private double routeProgress;
    private bool hasPlayback, replaying, joiningRoute;
    private RigidbodyType2D originalBodyType;
    private RigidbodyConstraints2D originalConstraints;
    private RigidbodyInterpolation2D originalInterpolation;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[32];
    private int routeGeneration = -1;

    public bool IsReplaying => replaying;
    public Vector2 ReplayVelocity { get; private set; }

    public void Configure(PartyWorld owner, float followDistance)
    {
        party = owner;
        character = GetComponent<BaseCharacter>();
        character.RegisterPartyFollower(this);
        distance = followDistance;
        distance = spacingPerMember * Mathf.Max(1f, followDistance / 1.4f);
        GetComponent<NPCMovementAI>()?.StopAI();
        BeginReplay();
    }

    private void BeginReplay()
    {
        if (replaying || character == null || character.rb == null) return;
        var agent = character.agent;
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh) { agent.ResetPath(); agent.isStopped = true; }
            agent.enabled = false;
        }
        var body = character.rb;
        originalBodyType = body.bodyType;
        originalConstraints = body.constraints;
        originalInterpolation = body.interpolation;
        body.linearVelocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.constraints &= ~(RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY);
        hasPlayback = false;
        routeGeneration = -1;
        ReplayVelocity = Vector2.zero;
        replaying = true;
    }

    private void EndReplay()
    {
        if (!replaying) return;
        replaying = false;
        ReplayVelocity = Vector2.zero;
        hasPlayback = false;
        if (character == null || character.rb == null) return;
        var body = character.rb;
        body.linearVelocity = Vector2.zero;
        body.bodyType = originalBodyType;
        body.constraints = originalConstraints;
        body.interpolation = originalInterpolation;
    }

    // El combate recupera el agente antes de calcular sus posiciones.
    public void StopFollowing(bool resetProgress = true)
    {
        EndReplay();
        if (character == null || character.agent == null) return;
        var agent = character.agent;
        if (!agent.enabled)
        {
            if (!NavMesh.SamplePosition(transform.position, out var hit, .75f, NavMesh.AllAreas)) return;
            if (Vector2.Distance(transform.position, hit.position) > .05f)
            {
                var p = new Vector3(hit.position.x, hit.position.y, transform.position.z);
                transform.position = p;
                if (character.rb != null) character.rb.position = p;
            }
            agent.enabled = true;
        }
        if (agent.isOnNavMesh) { agent.ResetPath(); agent.isStopped = true; }
    }

    public void ResumeFollowing() => BeginReplay();

    // Solo los teletransportes explícitos del líder reagrupan al compañero.
    public bool RecoverNearLeader(bool leaderWarped, bool allowVisible = false)
    {
        if (!leaderWarped || character == null || party == null ||
            !party.TryRecoveryPoint(character, distance, minimumSeparation, true, out var target)) return false;
        if (character.rb != null) character.rb.position = target;
        transform.position = new Vector3(target.x, target.y, transform.position.z);
        hasPlayback = false;
        ReplayVelocity = Vector2.zero;
        return true;
    }

    private void FixedUpdate()
    {
        if (character == null || party == null || SaveService.IsLoading) return;
        var player = BaseCharacter.PlayerInstance;
        if (character.characterState != CharacterState.Exploration ||
            player == null || player.characterState != CharacterState.Exploration)
        {
            ReplayVelocity = Vector2.zero;
            return;
        }
        if (!replaying) BeginReplay();
        if (!replaying) return;
        ReplayVelocity = Vector2.zero;
        double end = party.RouteDistance - distance;
        if (end < party.RouteStart || !party.TryRoutePosition(end, out _)) return;
        var body = character.rb;
        Vector2 current = body.position;
        if (!hasPlayback || routeGeneration != party.RouteGeneration || routeProgress < party.RouteStart)
        {
            if (!party.TryNearestRouteDistance(current, end, out routeProgress)) return;
            routeGeneration = party.RouteGeneration;
            hasPlayback = true;
            joiningRoute = true;
        }

        float speed = Mathf.Max(character.characterData.walkSpeed, character.characterData.runSpeed) * 1.5f;
        float step = speed * Time.fixedDeltaTime;
        if (joiningRoute)
        {
            if (!party.TryRoutePosition(routeProgress, out var anchor)) return;
            Vector2 next = Vector2.MoveTowards(current, anchor, step);
            if (!CanPassDynamic(body, next - current)) return;
            body.MovePosition(next);
            ReplayVelocity = (next - current) / Time.fixedDeltaTime;
            if (Vector2.Distance(next, anchor) < .01f) joiningRoute = false;
            return;
        }

        double nextProgress = System.Math.Min(end, routeProgress + step);
        if (nextProgress <= routeProgress || !party.TryRoutePosition(nextProgress, out var position)) return;
        if (!CanPassDynamic(body, position - current)) return;
        body.MovePosition(position);
        ReplayVelocity = (position - current) / Time.fixedDeltaTime;
        routeProgress = nextProgress;
    }

    // La ruta ya contiene los giros de Link. Solo se espera ante obstáculos móviles.
    private bool CanPassDynamic(Rigidbody2D body, Vector2 delta)
    {
        float length = delta.magnitude;
        if (length < .0001f) return true;
        var filter = new ContactFilter2D();
        filter.SetLayerMask(character.characterData.obstacleLayer);
        filter.useTriggers = false;
        int count = body.Cast(delta / length, filter, hits, length + .01f);
        for (int i = 0; i < count; i++)
        {
            var collider = hits[i].collider;
            if (collider == null || collider.GetComponentInParent<BaseCharacter>() != null) continue;
            if (collider.GetComponentInParent<Door>() != null || collider.GetComponentInParent<PushableObject>() != null)
                return false;
        }
        return true;
    }

    private void OnDisable()
    {
        party?.SaveCharacterResources(character);
        EndReplay();
    }
}
