using UnityEngine;

// Mantiene Horizontal/Vertical para los controllers originales de Player y NPC.
// Los controllers con Blend Trees reciben además orientación cardinal persistente,
// velocidad y una orientación independiente para las acciones bloqueadas.
[RequireComponent(typeof(Animator))]
public class CharacterAnimator : MonoBehaviour
{
    private const string LockedFacingTag = "LockedFacing";
    private static readonly int FacingXHash = Animator.StringToHash("FacingX");
    private static readonly int FacingYHash = Animator.StringToHash("FacingY");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int ActionFacingXHash = Animator.StringToHash("ActionFacingX");
    private static readonly int ActionFacingYHash = Animator.StringToHash("ActionFacingY");

    private Animator anim;
    private RuntimeAnimatorController cachedController;
    private bool parametersCached;
    private bool supportsDirectionalBlendTrees;
    private Vector2 facingDirection = Vector2.down;
    private Vector2 actionFacingDirection = Vector2.down;
    private float facingScaleX;
    private float blendSpeed;
    private BaseCharacter character;
    private int actionStateHash;
    private AnimatorCullingMode previousCulling;
    private bool actionActive;
    private bool supportsActions;
    private bool supportsJump;
    private bool supportsCombatIdle;
    private bool supportsStunnedSpeed;
    private string poseState;
    private int poseHash;
    private Vector2 poseDirection;
    private AnimatorCullingMode defeatPreviousCulling;
    public bool DefeatActive { get; private set; }

    private void Awake()
    {
        anim = GetComponent<Animator>();
        character = GetComponent<BaseCharacter>();
        facingScaleX = Mathf.Abs(transform.localScale.x);
        RefreshControllerParameters();
    }

    private void LateUpdate()
    {
        if (anim == null) return;
        RefreshControllerParameters();
        if (actionActive && !IsActionState())
        {
            actionActive = false;
            anim.cullingMode = previousCulling;
            anim.SetFloat("ActionSpeed", 1f);
        }
        if (!supportsDirectionalBlendTrees || anim.layerCount == 0) return;
        if (supportsCombatIdle && character != null)
            anim.SetBool("CombatIdle", character.characterState == CharacterState.Battle);

        // Los clips derechos existentes animan scale.x=-1; los otros no siempre
        // tienen esa curva. Asignar el signo (sin multiplicarlo) evita que un hijo
        // del árbol herede el espejo anterior, sin cambiar los clips compartidos.
        Vector2 direction = anim.GetCurrentAnimatorStateInfo(0).IsTag(LockedFacingTag)
            ? actionFacingDirection : facingDirection;
        Vector3 scale = transform.localScale;
        scale.x = direction.x > 0f ? -facingScaleX : facingScaleX;
        transform.localScale = scale;
    }

    // Orientación cardinal persistente (última dirección de movimiento válida).
    public Vector2 FacingDirection => facingDirection;

    // Orientación fijada por la acción en curso (Roll/Grab); la usan los estados con tag LockedFacing.
    public Vector2 ActionFacingDirection => actionFacingDirection;

    public void UpdateAnimations(Vector2 velocity = default)
    {
        if (anim == null || DefeatActive) return;
        RefreshControllerParameters();

        bool isMoving = velocity.sqrMagnitude > 0.01f;
        Vector2 direction = isMoving ? ToCardinalDirection(velocity) : Vector2.zero;

        // Se conserva exactamente el contrato anterior para Player/NPC sin árboles.
        anim.SetFloat("Horizontal", direction.x);
        anim.SetFloat("Vertical", direction.y);

        if (isMoving) facingDirection = direction;
        // El eje dominante conserva walk=.5 y run=1 también con input diagonal.
        blendSpeed = isMoving ? Mathf.Max(Mathf.Abs(velocity.x), Mathf.Abs(velocity.y)) : 0f;
        WriteBlendTreeParameters();
    }

    public void SetFacingDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.001f) return;
        facingDirection = ToCardinalDirection(direction);
        blendSpeed = 0f;
        RefreshControllerParameters();
        WriteBlendTreeParameters();
    }

    // Orienta al personaje cuando está quieto o prepara una acción.
    // Durante la marcha se usa UpdateAnimations para conservar las transiciones.
    public void FaceBattleDirection(Vector2 direction)
    {
        if (DefeatActive || direction.sqrMagnitude <= 0.001f) return;
        UpdateAnimations(Vector2.zero);
        SetFacingDirection(direction);
        if (anim == null || supportsDirectionalBlendTrees || anim.layerCount == 0) return;

        string side = facingDirection == Vector2.left ? "Left" : facingDirection == Vector2.right ? "Right" :
            facingDirection == Vector2.up ? "Back" : "Front";
        foreach (string prefix in new[] { "Idle_", "Link_Idle_" })
        {
            int state = Animator.StringToHash("Base Layer." + prefix + side);
            if (anim.HasState(0, state)) { anim.Play(state, 0, 0f); break; }
        }
    }

    public void SetActionFacingDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.001f) return;
        actionFacingDirection = ToCardinalDirection(direction);
        SetFacingDirection(actionFacingDirection);
    }

    // Attack y Cast contienen un estado por dirección en la capa base.
    // La duración opcional permite sincronizar la presentación con el impacto del combate.
    public bool PlayAction(bool casting, Vector2 direction, float duration = 0f)
    {
        if (DefeatActive || anim == null || !anim.isActiveAndEnabled || !supportsActions || character == null ||
            character.characterData == null || character.characterData.battleVisuals == null) return false;
        if (direction.sqrMagnitude <= .001f) direction = facingDirection;
        direction = ToCardinalDirection(direction);
        var clip = character.characterData.battleVisuals.ActionClip(casting, direction);
        if (clip == null) return false;
        string side = direction == Vector2.left ? "Left" : direction == Vector2.right ? "Right" :
            direction == Vector2.up ? "Back" : "Front";
        int stateHash = Animator.StringToHash("Base Layer." + (casting ? "Cast" : "Attack") + "." + side);
        if (!anim.HasState(0, stateHash)) return false;

        if (!actionActive) previousCulling = anim.cullingMode;
        actionActive = true;
        actionStateHash = stateHash;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        SetActionFacingDirection(direction);
        anim.SetFloat("ActionSpeed", duration > 0f ? Mathf.Max(.01f, clip.length / duration) : 1f);
        anim.ResetTrigger("AttackAction");
        anim.ResetTrigger("CastAction");
        if (supportsJump) anim.ResetTrigger("JumpAction");
        // Tras un salto puede haber un cambio a Idle pendiente. Entrar al estado
        // direccional evita que ese cambio consuma o interrumpa el trigger.
        anim.Play(stateHash, 0, 0f);
        anim.Update(0f);
        if (anim.GetCurrentAnimatorStateInfo(0).fullPathHash != stateHash)
        {
            StopAction();
            return false;
        }
        return true;
    }

    public bool PlayJump(Vector2 direction, float duration)
    {
        if (DefeatActive || anim == null || !anim.isActiveAndEnabled || !supportsJump) return false;
        if (direction.sqrMagnitude <= .001f) direction = facingDirection;
        direction = ToCardinalDirection(direction);
        string side = direction == Vector2.left ? "Left" : direction == Vector2.right ? "Right" :
            direction == Vector2.up ? "Back" : "Front";
        int stateHash = Animator.StringToHash("Base Layer.Jump." + side);
        if (!anim.HasState(0, stateHash)) return false;
        if (!actionActive) previousCulling = anim.cullingMode;
        actionActive = true;
        actionStateHash = stateHash;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        SetActionFacingDirection(direction);
        anim.SetFloat("ActionSpeed", 1f);
        anim.ResetTrigger("AttackAction");
        anim.ResetTrigger("CastAction");
        anim.ResetTrigger("JumpAction");
        if (anim.GetCurrentAnimatorStateInfo(0).fullPathHash == stateHash) anim.Play(stateHash, 0, 0f);
        else anim.SetTrigger("JumpAction");
        anim.Update(0f);
        if (!IsActionState()) { StopAction(); return false; }
        var clips = anim.GetCurrentAnimatorClipInfo(0);
        if (clips.Length > 0 && duration > 0f)
            anim.SetFloat("ActionSpeed", Mathf.Max(.01f, clips[0].clip.length / duration));
        return true;
    }

    // Cambia la dirección del salto sin reiniciar sus fotogramas.
    public void UpdateJumpFacing(Vector2 direction)
    {
        if (!actionActive || !supportsJump || anim == null || direction.sqrMagnitude <= .001f) return;
        direction = ToCardinalDirection(direction);
        if (direction == actionFacingDirection) return;
        string side = direction == Vector2.left ? "Left" : direction == Vector2.right ? "Right" :
            direction == Vector2.up ? "Back" : "Front";
        int stateHash = Animator.StringToHash("Base Layer.Jump." + side);
        if (!anim.HasState(0, stateHash)) return;
        var state = anim.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != actionStateHash) return;
        float phase = Mathf.Clamp(state.normalizedTime, 0f, .999f);
        SetActionFacingDirection(direction);
        actionStateHash = stateHash;
        anim.Play(stateHash, 0, phase);
        anim.Update(0f);
    }

    private bool IsActionState() => anim != null && anim.layerCount > 0 &&
        (anim.GetCurrentAnimatorStateInfo(0).fullPathHash == actionStateHash ||
         (anim.IsInTransition(0) && anim.GetNextAnimatorStateInfo(0).fullPathHash == actionStateHash));

    public bool PlayDefeat()
    {
        if (DefeatActive) return true;
        if (anim == null || !anim.isActiveAndEnabled) return false;
        int state = Animator.StringToHash("Base Layer.Dead");
        if (!anim.HasState(0, state)) state = Animator.StringToHash("Base Layer.Link_Dead");
        if (!anim.HasState(0, state)) return false;
        StopAction();
        DefeatActive = true;
        defeatPreviousCulling = anim.cullingMode;
        anim.SetFloat("Speed", 0f);
        if (supportsActions) { anim.ResetTrigger("AttackAction"); anim.ResetTrigger("CastAction"); }
        if (supportsJump) anim.ResetTrigger("JumpAction");
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.Play(state, 0, 0f);
        anim.Update(0f);
        return true;
    }

    public void ResetDefeat()
    {
        if (!DefeatActive) return;
        DefeatActive = false;
        if (anim != null && anim.isActiveAndEnabled)
        {
            anim.cullingMode = defeatPreviousCulling;
            int idle = Animator.StringToHash("Base Layer.Locomotion.Idle");
            if (anim.HasState(0, idle)) anim.Play(idle, 0, 0f);
        }
    }

    public void StopAction()
    {
        if (!actionActive || anim == null) return;
        anim.ResetTrigger("AttackAction");
        anim.ResetTrigger("CastAction");
        if (supportsJump) anim.ResetTrigger("JumpAction");
        if (IsActionState())
        {
            int idle = Animator.StringToHash("Base Layer.Locomotion.Idle");
            if (anim.HasState(0, idle)) anim.Play(idle, 0, 0f);
        }
        anim.SetFloat("ActionSpeed", 1f);
        anim.cullingMode = previousCulling;
        actionActive = false;
    }

    // El impacto usa un sprite temporal. La postura sigue el estado efectivo del combatiente.
    public void SetBattlePose(BattleParticipant actor)
    {
        if (poseHash == 0 && (actor == null || !(actor.IsBroken || actor.IsGuarding || actor.IsStunned))) return;
        if (!anim || !anim.isActiveAndEnabled || anim.layerCount == 0) return;
        var profile = character != null && character.characterData != null ? character.characterData.battleVisuals : null;
        var current = anim.GetCurrentAnimatorStateInfo(0);
        string state = null;
        if (actor != null && profile && !DefeatActive && !actionActive && blendSpeed < .01f)
        {
            if (actor.IsStunned) state = profile.enableStunnedAnimation ? profile.stunnedState : null;
            else if (actor.IsBroken) state = profile.breakState;
            else if (actor.IsGuarding) state = profile.guardState;
        }
        if (string.IsNullOrEmpty(state))
        {
            if (poseHash != 0 && current.fullPathHash == poseHash && !DefeatActive && !actionActive)
            {
                int idle = Animator.StringToHash("Base Layer.Locomotion.Idle_Attack");
                if (!anim.HasState(0, idle)) idle = Animator.StringToHash("Base Layer.Locomotion.Idle");
                if (anim.HasState(0, idle)) anim.Play(idle, 0, 0f);
            }
            poseHash = 0;
            return;
        }
        if (poseHash != 0 && current.fullPathHash == poseHash && poseState == state && poseDirection == facingDirection) return;
        string side = facingDirection == Vector2.up ? "Back" : facingDirection == Vector2.left ? "Left" :
            facingDirection == Vector2.right ? "Right" : "Front";
        int hash = Animator.StringToHash("Base Layer." + state + "." + side);
        if (!anim.HasState(0, hash)) return;
        poseState = state;
        poseDirection = facingDirection;
        poseHash = hash;
        if (actor.IsStunned && supportsStunnedSpeed) anim.SetFloat("StunnedSpeed", Mathf.Max(.1f, profile.stunnedSpeed));
        anim.Play(hash, 0, 0f);
    }

    private void OnDisable()
    {
        poseHash = 0;
        if (actionActive) StopAction();
    }

    private void RefreshControllerParameters()
    {
        if (anim == null) return;
        RuntimeAnimatorController controller = anim.runtimeAnimatorController;
        if (parametersCached && cachedController == controller) return;

        cachedController = controller;
        supportsCombatIdle = false;
        supportsStunnedSpeed = false;
        parametersCached = true;
        bool attack = false, cast = false, speed = false, jump = false;
        int supportedParameters = 0;
        if (controller != null)
        {
            foreach (AnimatorControllerParameter parameter in anim.parameters)
            {
                if (parameter.name == "StunnedSpeed" && parameter.type == AnimatorControllerParameterType.Float)
                    supportsStunnedSpeed = true;
                if (parameter.name == "CombatIdle" && parameter.type == AnimatorControllerParameterType.Bool)
                    supportsCombatIdle = true;
                if (parameter.name == "AttackAction" && parameter.type == AnimatorControllerParameterType.Trigger) attack = true;
                if (parameter.name == "CastAction" && parameter.type == AnimatorControllerParameterType.Trigger) cast = true;
                if (parameter.name == "ActionSpeed" && parameter.type == AnimatorControllerParameterType.Float) speed = true;
                if (parameter.name == "JumpAction" && parameter.type == AnimatorControllerParameterType.Trigger) jump = true;
                if (parameter.type != AnimatorControllerParameterType.Float) continue;
                int hash = parameter.nameHash;
                if (hash == FacingXHash || hash == FacingYHash || hash == SpeedHash ||
                    hash == ActionFacingXHash || hash == ActionFacingYHash)
                    supportedParameters++;
            }
        }
        supportsDirectionalBlendTrees = supportedParameters == 5;
        supportsActions = attack && cast && speed;
        supportsJump = jump && speed;
        WriteBlendTreeParameters();
    }

    private void WriteBlendTreeParameters()
    {
        if (anim == null || !supportsDirectionalBlendTrees) return;
        anim.SetFloat(FacingXHash, facingDirection.x);
        anim.SetFloat(FacingYHash, facingDirection.y);
        anim.SetFloat(SpeedHash, blendSpeed);
        anim.SetFloat(ActionFacingXHash, actionFacingDirection.x);
        anim.SetFloat(ActionFacingYHash, actionFacingDirection.y);
    }

    private static Vector2 ToCardinalDirection(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            return direction.x > 0f ? Vector2.right : Vector2.left;
        return direction.y > 0f ? Vector2.up : Vector2.down;
    }
}
