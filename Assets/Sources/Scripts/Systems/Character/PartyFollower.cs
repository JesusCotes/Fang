using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Sigue la trayectoria de Link y recupera al compañero cuando queda fuera de vista.
public class PartyFollower : MonoBehaviour
{
    [Header("Seguimiento")]
    [SerializeField, Min(.3f)] private float minimumSeparation = .7f;
    [SerializeField, Min(.5f)] private float stuckSeconds = 3f;
    [SerializeField, Min(3f)] private float recoveryDistance = 12f;

    private BaseCharacter character;
    private PartyWorld party;
    private float distance, nextPath, nextRecovery, lastMovedAt;
    private Vector3 lastTarget, lastPosition;
    private bool hasTarget;
    private Coroutine fade;
    private SpriteRenderer fadingSprite;
    private float originalAlpha;

    public void Configure(PartyWorld owner, float followDistance)
    {
        party = owner;
        character = GetComponent<BaseCharacter>();
        distance = followDistance;
        lastPosition = transform.position;
        lastMovedAt = Time.time;
        var agent = character.agent;
        if (agent != null)
        {
            agent.updateRotation = false;
            agent.updateUpAxis = false;
            agent.stoppingDistance = .1f;
            agent.autoBraking = true;
        }
        GetComponent<NPCMovementAI>()?.StopAI();
    }

    public void StopFollowing(bool resetProgress = true)
    {
        if (fade != null) { StopCoroutine(fade); fade = null; RestoreAlpha(); }
        hasTarget = false;
        if (resetProgress)
        {
            lastPosition = transform.position;
            lastMovedAt = Time.time;
        }
        if (character != null && character.agent != null && character.agent.isActiveAndEnabled && character.agent.isOnNavMesh)
        {
            character.agent.ResetPath();
            character.agent.isStopped = true;
        }
    }

    // Recupera el seguimiento desde la posición real al terminar el combate.
    public void ResumeFollowing()
    {
        StopFollowing();
        nextPath = 0;
        nextRecovery = 0;
        if (character != null) character.UpdateAnimations(Vector2.zero);
    }
    public bool RecoverNearLeader(bool leaderWarped)
    {
        if (character == null || party == null || character.characterState != CharacterState.Exploration ||
            !party.TryRecoveryPoint(character, distance, minimumSeparation, leaderWarped, out var target)) return false;
        var agent = character.agent;
        if (agent == null || !agent.isActiveAndEnabled) return false;
        // Una recuperación automática no debe saltarse una puerta cerrada.
        if (!leaderWarped && (!agent.isOnNavMesh || BaseCharacter.PlayerInstance == null ||
            !PartyNavigation.TryPath(character, BaseCharacter.PlayerInstance.transform.position, out _))) return false;
        bool visibleDestination = PartyWorld.InView(Camera.main, target);
        if (agent.isOnNavMesh)
        {
            if (!agent.Warp(target)) return false;
        }
        else
        {
            agent.enabled = false;
            transform.position = target;
            if (character.rb != null) character.rb.position = target;
            agent.enabled = true;
            if (!agent.isOnNavMesh) return false;
        }
        StopFollowing();
        nextPath = 0;
        if (visibleDestination && !leaderWarped)
        {
            if (fade != null) StopCoroutine(fade);
            RestoreAlpha();
            fadingSprite = GetComponentInChildren<SpriteRenderer>();
            if (fadingSprite != null)
            {
                originalAlpha = fadingSprite.color.a;
                fade = StartCoroutine(FadeIn());
            }
        }
        return true;
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0;
        while (fadingSprite != null && elapsed < .3f)
        {
            var color = fadingSprite.color;
            color.a = originalAlpha * Mathf.Clamp01(elapsed / .3f);
            fadingSprite.color = color;
            elapsed += Time.deltaTime;
            yield return null;
        }
        RestoreAlpha();
        fade = null;
    }

    private void RestoreAlpha()
    {
        if (fadingSprite == null) return;
        var color = fadingSprite.color;
        color.a = originalAlpha;
        fadingSprite.color = color;
        fadingSprite = null;
    }

    private void OnDisable()
    {
        party?.SaveCharacterResources(character);
        RestoreAlpha();
    }

    private void Update()
    {
        if (SaveService.IsLoading || character == null || party == null || character.characterState != CharacterState.Exploration) return;
        var player = BaseCharacter.PlayerInstance;
        var agent = character.agent;
        if (agent == null || !agent.isActiveAndEnabled) return;
        if (player == null || player.characterState != CharacterState.Exploration)
        {
            if (agent.isOnNavMesh && !agent.isStopped) StopFollowing();
            return;
        }
        if (Vector2.Distance(transform.position, lastPosition) >= .08f)
        {
            lastPosition = transform.position;
            lastMovedAt = Time.time;
        }
        float leaderGap = Vector2.Distance(transform.position, player.transform.position);
        bool stalled = Time.time - lastMovedAt >= stuckSeconds;
        if (Time.time >= nextRecovery && (leaderGap > recoveryDistance || (stalled && leaderGap > distance + 1)))
        {
            nextRecovery = Time.time + .75f;
            if (RecoverNearLeader(false)) return;
        }
        if (!agent.isOnNavMesh)
        {
            if (Time.time >= nextRecovery)
            {
                nextRecovery = Time.time + .75f;
                RecoverNearLeader(false);
            }
            return;
        }
        if (Time.time < nextPath) return;
        nextPath = Time.time + .2f;
        if (!party.TryFollowPoint(character, distance, minimumSeparation, out var target))
        {
            if (!agent.isStopped) StopFollowing(false);
            return;
        }
        float gap = Vector2.Distance(transform.position, target);
        if (gap < .14f) { StopFollowing(); return; }
        if (hasTarget && agent.hasPath && !agent.isStopped && !stalled &&
            Vector2.Distance(lastTarget, target) < .12f &&
            agent.remainingDistance > agent.stoppingDistance + .12f &&
            PartyNavigation.Clear(character, agent.path, out _)) return;
        if (!PartyNavigation.TryPath(character, target, out var path))
        {
            if (!agent.isStopped) StopFollowing(false);
            return;
        }
        agent.speed = Mathf.Clamp(gap * 2.5f, .35f,
            Mathf.Max(character.characterData.walkSpeed, character.characterData.runSpeed) * 1.5f);
        agent.isStopped = false;
        hasTarget = agent.SetPath(path);
        lastTarget = target;
    }
}
