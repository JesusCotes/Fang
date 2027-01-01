using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Anclaje con colisiones y reproducción de la trayectoria con el cuerpo desactivado.
public class PartyFollower : MonoBehaviour
{
    private enum FollowState { Suspended, Anchoring, Following, WaitingForBox }

    [Header("Depuración")]
    [SerializeField] private bool drawFollowDebug = true;
    [SerializeField] private bool logFollowTransitions = true;

    private BaseCharacter character;
    private PartyWorld party;
    private FollowState state;
    private float nextPlan;
    private int memberIndex;
    private bool recoveringForBox;
    private Vector2 lastBoxPosition;
    public Vector2 BoxMotionVelocity { get; private set; }
    public bool IsWaitingForBox => state == FollowState.WaitingForBox;
    private float distance => party.FollowSpacing * memberIndex;
    private float delay => party.FollowDelay * memberIndex;
    private float minimumSeparation => party.MinimumSeparation;
    private float boxWaitDistance => party.BoxWaitDistance;
    private double playbackTime, anchorTime;
    private int generation;
    private Vector2 anchor;
    private Vector2 expectedPosition;
    private bool hasAnchor, hasAnchorTime, bodyInReplay, hasExpectedPosition;
    private Vector3[] initialBridge;
    private int bridgeCorner;
    private string stateReason = "Sin iniciar";
    private RigidbodyType2D originalBodyType;
    private RigidbodyConstraints2D originalConstraints;
    private RigidbodyInterpolation2D originalInterpolation;
    private readonly List<Collider2D> disabledBodies = new List<Collider2D>();

    public bool IsReplaying => state == FollowState.Following;
    public Vector2 ReplayVelocity { get; private set; }

    public void Configure(PartyWorld owner, int index)
    {
        party = owner;
        character = GetComponent<BaseCharacter>();
        character.RegisterPartyFollower(this);
        memberIndex = Mathf.Max(1, index);
        var body = character.rb;
        if (body != null)
        {
            originalBodyType = body.bodyType;
            originalConstraints = body.constraints;
            originalInterpolation = body.interpolation;
        }
        GetComponent<NPCMovementAI>()?.StopAI();
        BeginAnchor("Incorporación al grupo");
    }

    private void SetState(FollowState value, string reason)
    {
        if (state == value && stateReason == reason) return;
        state = value;
        stateReason = reason;
        ReplayVelocity = Vector2.zero;
        if (logFollowTransitions) Debug.Log("[PartyFollower] " + name + " — " + value + ": " + reason, this);
    }

    private void RestoreBody()
    {
        foreach (var collider in disabledBodies)
            if (collider != null) collider.enabled = true;
        disabledBodies.Clear();
        if (!bodyInReplay || character == null || character.rb == null) return;
        var body = character.rb;
        body.linearVelocity = Vector2.zero;
        body.bodyType = originalBodyType;
        body.constraints = originalConstraints;
        body.interpolation = originalInterpolation;
        bodyInReplay = false;
        hasExpectedPosition = false;
    }

    private bool EnableAgent()
    {
        if (character == null || character.agent == null) return false;
        var agent = character.agent;
        if (!agent.enabled)
        {
            if (!NavMesh.SamplePosition(transform.position, out var hit, .75f, NavMesh.AllAreas)) return false;
            if (Vector2.Distance(transform.position, hit.position) > .05f)
            {
                var p = new Vector3(hit.position.x, hit.position.y, transform.position.z);
                transform.position = p;
                if (character.rb != null) character.rb.position = p;
            }
            agent.enabled = true;
        }
        return agent.isOnNavMesh;
    }

    private void BeginAnchor(string reason)
    {
        RestoreBody();
        initialBridge = null;
        bridgeCorner = 0;
        hasAnchor = false;
        nextPlan = 0;
        EnableAgent();
        SetState(FollowState.Anchoring, reason);
    }

    private bool AttachToHistory(double time, bool prepareBridge = false)
    {
        if (prepareBridge)
        {
            if (!party.TrySampleMovement(time, out var firstPoint)) return false;
            var path = new NavMeshPath();
            var destination = new Vector3(firstPoint.x, firstPoint.y, transform.position.z);
            if (!NavMesh.CalculatePath(transform.position, destination, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete || path.corners.Length == 0 ||
                !PartyNavigation.Clear(character, path, out _)) return false;
            initialBridge = path.corners;
            bridgeCorner = 1;
        }
        var agent = character.agent;
        if (agent != null && agent.isActiveAndEnabled)
        {
            if (agent.isOnNavMesh) { agent.ResetPath(); agent.isStopped = true; }
            agent.enabled = false;
        }
        var body = character.rb;
        body.linearVelocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.constraints &= ~(RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY);
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        bodyInReplay = true;
        foreach (var collider in GetComponentsInChildren<Collider2D>(true))
        {
            if (!collider.enabled || collider.isTrigger || collider.attachedRigidbody != body ||
                collider.GetComponentInParent<BaseCharacter>() != character) continue;
            disabledBodies.Add(collider);
            collider.enabled = false;
        }
        playbackTime = time;
        generation = party.HistoryGeneration;
        expectedPosition = body.position;
        hasExpectedPosition = true;
        SetState(FollowState.Following, "Anclaje alcanzado");
        return true;
    }

    // El combate necesita el cuerpo y el agente originales.
    public void StopFollowing(bool resetProgress = true)
    {
        RestoreBody();
        SetState(FollowState.Suspended, "Seguimiento suspendido");
        if (EnableAgent() && character.agent.isOnNavMesh)
        {
            character.agent.ResetPath();
            character.agent.isStopped = true;
        }
    }

    public void ResumeFollowing() => BeginAnchor("Fin del combate");

    public bool RecoverNearLeader(bool leaderWarped, bool allowVisible = false)
    {
        if (!leaderWarped || character == null || party == null ||
            !party.TryRecoveryPoint(character, distance, minimumSeparation, true, out var target)) return false;
        RestoreBody();
        if (character.agent != null) character.agent.enabled = false;
        if (character.rb != null) character.rb.position = target;
        transform.position = new Vector3(target.x, target.y, transform.position.z);
        BeginAnchor("Teletransporte del líder");
        return true;
    }

    private void FixedUpdate()
    {
        if (character == null || party == null || character.rb == null || SaveService.IsLoading) return;
        var player = BaseCharacter.PlayerInstance;
        if (player == null || player.characterState != CharacterState.Exploration ||
            character.characterState != CharacterState.Exploration) return;
        if (party.LeaderGrabbing)
        {
            if (state != FollowState.WaitingForBox)
            {
                RestoreBody();
                EnableAgent();
                hasAnchor = false;
                nextPlan = 0;
                recoveringForBox = false;
                lastBoxPosition = transform.position;
                BoxMotionVelocity = Vector2.zero;
                SetState(FollowState.WaitingForBox, "Link está agarrando una caja");
            }
            float gap = Vector2.Distance(character.rb.position, player.transform.position);
            if (!recoveringForBox && gap > boxWaitDistance)
            {
                recoveringForBox = true;
                hasAnchor = false;
                nextPlan = 0;
            }
            if (recoveringForBox && (gap <= party.BoxReturnDistance + .15f ||
                (hasAnchor && gap <= boxWaitDistance && Vector2.Distance(character.rb.position, anchor) <= .15f)))
            {
                recoveringForBox = false;
                hasAnchor = false;
            }
            if (recoveringForBox) MoveToAnchor(player, false, party.BoxReturnDistance);
            else StopAgent();
            return;
        }
        if (state == FollowState.WaitingForBox) BeginAnchor("Link soltó la caja");
        if (state == FollowState.Suspended) return;
        if (state == FollowState.Following && generation != party.HistoryGeneration)
            BeginAnchor("El historial cambió");
        if (state == FollowState.Anchoring)
        {
            MoveToAnchor(player, true);
            return;
        }
        if (state != FollowState.Following) return;
        ReplayVelocity = Vector2.zero;
        if (hasExpectedPosition && Vector2.Distance(character.rb.position, expectedPosition) > .35f)
        {
            BeginAnchor("Desplazamiento externo del compañero");
            return;
        }
        if (playbackTime < party.OldestMovementTime)
        {
            BeginAnchor("La huella salió del historial");
            return;
        }
        if (!party.TryReplayTime(delay, distance, out double targetTime)) return;
        if (targetTime + .001 < playbackTime)
        {
            // El anclaje inicial puede preceder a la primera huella con retraso.
            return;
        }
        // El tramo inicial se calculó al anclar. Solo se consume cuando hay huellas.
        if (initialBridge != null)
        {
            var bridgeBody = character.rb;
            Vector2 bridgePosition = bridgeBody.position;
            float step = Mathf.Max(character.characterData.walkSpeed, character.characterData.runSpeed) *
                1.5f * Time.fixedDeltaTime;
            while (bridgeCorner < initialBridge.Length &&
                Vector2.Distance(bridgePosition, initialBridge[bridgeCorner]) < .035f) bridgeCorner++;
            if (bridgeCorner < initialBridge.Length)
            {
                Vector2 next = Vector2.MoveTowards(bridgePosition, initialBridge[bridgeCorner], step);
                bridgeBody.MovePosition(next);
                expectedPosition = next;
                ReplayVelocity = (next - bridgePosition) / Time.fixedDeltaTime;
                return;
            }
            initialBridge = null;
        }
        double nextTime = System.Math.Min(targetTime, playbackTime + Time.fixedDeltaTime * 1.5);
        if (!party.TrySampleMovement(nextTime, out var target))
        {
            BeginAnchor("La huella ya no está disponible");
            return;
        }
        var body = character.rb;
        Vector2 current = body.position;
        // En seguimiento se reproduce la ruta sin esquivar ni recalcular.
        body.MovePosition(target);
        expectedPosition = target;
        hasExpectedPosition = true;
        ReplayVelocity = (target - current) / Time.fixedDeltaTime;
        playbackTime = nextTime;
    }

    private void StopAgent()
    {
        var agent = character.agent;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.isStopped)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
        ReplayVelocity = Vector2.zero;
    }

    // Durante la espera, la animación utiliza el desplazamiento visible del agente.
    private void Update()
    {
        if (!IsWaitingForBox) return;
        Vector2 position = transform.position;
        Vector2 velocity = (position - lastBoxPosition) / Mathf.Max(Time.deltaTime, .0001f);
        lastBoxPosition = position;
        BoxMotionVelocity = recoveringForBox
            ? Vector2.Lerp(BoxMotionVelocity, velocity, 1f - Mathf.Exp(-20f * Time.deltaTime))
            : Vector2.zero;
    }

    private void MoveToAnchor(BaseCharacter player, bool attach, float? desiredDistance = null)
    {
        if (!EnableAgent()) return;
        var agent = character.agent;
        if (Time.time >= nextPlan || !hasAnchor)
        {
            nextPlan = Time.time + .5f;
            double time = 0;
            bool hasTime = attach && party.TryReplayTime(delay, distance, out time);
            hasAnchorTime = hasTime;
            anchorTime = time;
            if (hasTime && party.TrySampleMovement(time, out var point))
                anchor = point;
            else if (party.TryRecoveryPoint(character, desiredDistance ?? distance, minimumSeparation, true, out var safe))
                anchor = safe;
            else { StopAgent(); return; }
            hasAnchor = true;
            if (attach && Vector2.Distance(character.rb.position, anchor) <= .12f)
            {
                if (hasAnchorTime) AttachToHistory(anchorTime);
                else if (!AttachToHistory(party.MovementTime, true)) StopAgent();
                return;
            }
            var destination = new Vector3(anchor.x, anchor.y, transform.position.z);
            if (!PartyNavigation.TryPath(character, destination, out var path))
            {
                hasAnchor = false;
                StopAgent();
                return;
            }
            agent.speed = Mathf.Max(character.characterData.walkSpeed, character.characterData.runSpeed) * 1.5f;
            agent.stoppingDistance = .1f;
            agent.autoBraking = true;
            agent.isStopped = false;
            agent.SetPath(path);
        }
        if (attach && hasAnchor && Vector2.Distance(character.rb.position, anchor) <= .12f)
        {
            if (hasAnchorTime) AttachToHistory(anchorTime);
            else if (!AttachToHistory(party.MovementTime, true)) StopAgent();
        }
    }

    private void OnDisable()
    {
        party?.SaveCharacterResources(character);
        RestoreBody();
        state = FollowState.Suspended;
    }

    private void OnDrawGizmos()
    {
        if (!drawFollowDebug || !Application.isPlaying || party == null) return;
        party.DrawMovementHistory(playbackTime);
        if (hasAnchor)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(anchor, .22f);
            Gizmos.DrawLine(transform.position, anchor);
        }
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * .7f, state + " · " + stateReason);
#endif
    }
}
