using UnityEngine;

// Mantiene Horizontal/Vertical para los controllers originales de Player y NPC.
// Los controllers con Blend Trees reciben además orientación cardinal persistente,
// velocidad y una orientación independiente para las acciones bloqueadas.
public class CharacterAnimator : MonoBehaviour
{
    private const string LockedFacingTag = "LockedFacing";
    private static readonly int FacingXHash = Animator.StringToHash("FacingX");
    private static readonly int FacingYHash = Animator.StringToHash("FacingY");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int BreakActiveHash = Animator.StringToHash("BreakActive");
    private static readonly int ActionFacingXHash = Animator.StringToHash("ActionFacingX");
    private static readonly int ActionFacingYHash = Animator.StringToHash("ActionFacingY");

    public enum OrientationMode { Automatic, IndependentDirections, MirrorLeft, MirrorRight, Fixed }
    [Tooltip("Automatic conserva el espejo de los Blend Trees originales. MirrorLeft usa arte izquierdo para mirar a la derecha. Fixed mantiene la vista frontal.")]
    [SerializeField] private OrientationMode orientation = OrientationMode.Automatic;
    private OrientationMode lastOrientation;
    private bool refreshFacing;
    private OrientationMode ActiveOrientation =>
        character && character.characterData && character.characterData.battleVisuals &&
        character.characterData.battleVisuals.fixedFront ? OrientationMode.Fixed : orientation;
    private readonly System.Collections.Generic.Dictionary<int, AnimatorControllerParameterType> parameters = new();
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
    private bool supportsJump;
    private bool supportsCombatIdle;
    private bool supportsStunnedSpeed;
    private string poseState;
    private int poseHash;
    private BattlePoseIcon poseIcon;
    private Vector2 poseDirection;
    private AnimatorCullingMode defeatPreviousCulling;
    public bool DefeatActive { get; private set; }

    private void Awake()
    {
        anim = GetComponent<Animator>();
        character = GetComponent<BaseCharacter>();
        facingScaleX = Mathf.Abs(transform.localScale.x);
        WriteBlendTreeParameters();
    }

    private void LateUpdate()
    {
        if (!Ready) return;
        if (actionActive && !IsActionState())
        {
            actionActive = false;
            anim.cullingMode = previousCulling;
            SetFloat("ActionSpeed", 1f);
        }
        var mode = ActiveOrientation;
        if (refreshFacing || mode != lastOrientation)
        {
            refreshFacing = false;
            lastOrientation = mode;
            WriteBlendTreeParameters();
        }
        if (!supportsDirectionalBlendTrees && mode == OrientationMode.Automatic) return;
        if (supportsCombatIdle && character != null)
            SetBool("CombatIdle", character.characterState == CharacterState.Battle);

        // Los clips derechos existentes animan scale.x=-1; los otros no siempre
        // tienen esa curva. Asignar el signo (sin multiplicarlo) evita que un hijo
        // del árbol herede el espejo anterior, sin cambiar los clips compartidos.
        Vector2 direction = anim.GetCurrentAnimatorStateInfo(0).IsTag(LockedFacingTag)
            ? actionFacingDirection : facingDirection;
        Vector3 scale = transform.localScale;
        bool flip = mode == OrientationMode.MirrorRight ? direction.x < 0f :
            (mode == OrientationMode.MirrorLeft || mode == OrientationMode.Automatic) && direction.x > 0f;
        scale.x = flip ? -facingScaleX : facingScaleX;
        transform.localScale = scale;
    }

    // Orientación cardinal persistente (última dirección de movimiento válida).
    public Vector2 FacingDirection => facingDirection;

    // Orientación fijada por la acción en curso (Roll/Grab); la usan los estados con tag LockedFacing.
    public Vector2 ActionFacingDirection => actionFacingDirection;

    // El árbol usa 0 / .5 / 1 independientemente de las unidades por segundo del mundo.
    public void UpdateLocomotion(Vector2 velocity, bool running)
    {
        float axis = Mathf.Max(Mathf.Abs(velocity.x), Mathf.Abs(velocity.y));
        UpdateAnimations(axis < .001f ? Vector2.zero : velocity * ((running ? 1f : .5f) / axis));
    }

    public void UpdateAnimations(Vector2 velocity = default)
    {
        if (DefeatActive) return;
        RefreshControllerParameters();

        bool isMoving = velocity.sqrMagnitude > 0.01f;
        Vector2 direction = isMoving ? ToCardinalDirection(velocity) : Vector2.zero;

        // Se conserva exactamente el contrato anterior para Player/NPC sin árboles.
        SetFloat("Horizontal", VisualDirection(direction).x);
        SetFloat("Vertical", VisualDirection(direction).y);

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
        if (!Ready || supportsDirectionalBlendTrees) return;

        string side = Side(VisualDirection(facingDirection));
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
        if (DefeatActive || !Ready || character == null ||
            character.characterData == null || character.characterData.battleVisuals == null) return false;
        if (direction.sqrMagnitude <= .001f) direction = facingDirection;
        direction = ToCardinalDirection(direction);
        var clip = character.characterData.battleVisuals.ActionClip(casting, VisualDirection(direction));
        if (clip == null) return false;
        string side = Side(VisualDirection(direction));
        int stateHash = Animator.StringToHash("Base Layer." + (casting ? "Cast" : "Attack") + "." + side);
        if (!anim.HasState(0, stateHash)) return false;

        if (!actionActive) previousCulling = anim.cullingMode;
        actionActive = true;
        actionStateHash = stateHash;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        SetActionFacingDirection(direction);
        SetFloat("ActionSpeed", duration > 0f ? Mathf.Max(.01f, clip.length / duration) : 1f);
        ResetTrigger("AttackAction");
        ResetTrigger("CastAction");
        if (supportsJump) ResetTrigger("JumpAction");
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

    // El efecto y la pose comparten el mismo reloj, incluso con FPS variables.
    internal void SampleAction(float normalizedTime)
    {
        if (!actionActive || !Ready || !IsActionState()) return;
        SetFloat("ActionSpeed", 0f);
        anim.Play(actionStateHash, 0, Mathf.Clamp(normalizedTime, 0f, .999f));
        anim.Update(0f);
    }

    public bool PlayJump(Vector2 direction, float duration)
    {
        if (DefeatActive || !Ready || !supportsJump) return false;
        if (direction.sqrMagnitude <= .001f) direction = facingDirection;
        direction = ToCardinalDirection(direction);
        string side = Side(VisualDirection(direction));
        int stateHash = Animator.StringToHash("Base Layer.Jump." + side);
        if (!anim.HasState(0, stateHash)) return false;
        if (!actionActive) previousCulling = anim.cullingMode;
        actionActive = true;
        actionStateHash = stateHash;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        SetActionFacingDirection(direction);
        SetFloat("ActionSpeed", 1f);
        ResetTrigger("AttackAction");
        ResetTrigger("CastAction");
        ResetTrigger("JumpAction");
        if (anim.GetCurrentAnimatorStateInfo(0).fullPathHash == stateHash) anim.Play(stateHash, 0, 0f);
        else SetTrigger("JumpAction");
        anim.Update(0f);
        if (!IsActionState()) { StopAction(); return false; }
        var clips = anim.GetCurrentAnimatorClipInfo(0);
        if (clips.Length > 0 && duration > 0f)
            SetFloat("ActionSpeed", Mathf.Max(.01f, clips[0].clip.length / duration));
        return true;
    }

    // Cambia la dirección del salto sin reiniciar sus fotogramas.
    public void UpdateJumpFacing(Vector2 direction)
    {
        if (!actionActive || !Ready || !supportsJump || direction.sqrMagnitude <= .001f) return;
        direction = ToCardinalDirection(direction);
        if (direction == actionFacingDirection) return;
        string side = Side(VisualDirection(direction));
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

    private bool IsActionState() => Ready &&
        (anim.GetCurrentAnimatorStateInfo(0).fullPathHash == actionStateHash ||
         (anim.IsInTransition(0) && anim.GetNextAnimatorStateInfo(0).fullPathHash == actionStateHash));

    public bool PlayDefeat()
    {
        if (DefeatActive) return true;
        if (!Ready) return false;
        int state = Animator.StringToHash("Base Layer.Dead");
        if (!anim.HasState(0, state)) state = Animator.StringToHash("Base Layer.Link_Dead");
        if (!anim.HasState(0, state)) return false;
        StopAction();
        DefeatActive = true;
        defeatPreviousCulling = anim.cullingMode;
        SetFloat("Speed", 0f);
        ResetTrigger("AttackAction"); ResetTrigger("CastAction");
        if (supportsJump) ResetTrigger("JumpAction");
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.Play(state, 0, 0f);
        anim.Update(0f);
        return true;
    }

    public void ResetDefeat()
    {
        if (!DefeatActive) return;
        DefeatActive = false;
        if (Ready)
        {
            anim.cullingMode = defeatPreviousCulling;
            int idle = Animator.StringToHash("Base Layer.Locomotion.Idle");
            if (anim.HasState(0, idle)) anim.Play(idle, 0, 0f);
        }
    }

    public void StopAction()
    {
        if (!actionActive) return;
        if (!anim) { actionActive = false; return; }
        ResetTrigger("AttackAction");
        ResetTrigger("CastAction");
        if (supportsJump) ResetTrigger("JumpAction");
        if (IsActionState())
        {
            int idle = Animator.StringToHash("Base Layer.Locomotion.Idle");
            if (anim.HasState(0, idle)) anim.Play(idle, 0, 0f);
        }
        SetFloat("ActionSpeed", 1f);
        anim.cullingMode = previousCulling;
        actionActive = false;
    }

    // El impacto usa un sprite temporal. La postura sigue el estado efectivo del combatiente.
    public void SetBattlePose(BattleParticipant actor, bool suppressPose = false)
    {
        bool alive = actor != null && !actor.IsDefeated && !DefeatActive;
        bool show = alive && !suppressPose && !actionActive &&
            (actor.IsBroken || actor.IsGuarding || actor.IsStunned);
        // La ruptura es persistente. Un impacto, aturdimiento o acción no equivale a recuperar aguante.
        if (Supports(BreakActiveHash, AnimatorControllerParameterType.Bool))
        {
            bool broken = alive && actor.IsBroken;
            if (anim.GetBool(BreakActiveHash) != broken) anim.SetBool(BreakActiveHash, broken);
            if (broken && !actor.IsStunned)
            {
                if (poseHash != 0) UpdatePoseState(null);
                poseIcon?.Hide();
                return;
            }
        }
        if (show || poseHash != 0) UpdatePoseState(show ? actor : null);
        var settings = character && character.characterData ? character.characterData.visualFallbacks : null;
        if (!show || poseHash != 0 || settings == null || !settings.enabled)
        {
            poseIcon?.Hide();
            return;
        }
        poseIcon ??= new BattlePoseIcon();
        poseIcon.Draw(character, actor, settings);
    }

    private void UpdatePoseState(BattleParticipant actor)
    {
        if (!Ready) { poseHash = 0; return; }
        var profile = character != null && character.characterData != null ? character.characterData.battleVisuals : null;
        var current = anim.GetCurrentAnimatorStateInfo(0);
        string state = null;
        if (actor != null && profile && !DefeatActive && !actionActive && blendSpeed < .01f)
        {
            if (actor.IsStunned) state = profile.enableStunnedAnimation ? profile.stunnedState : null;
            else if (actor.IsBroken) state = profile.breakState;
            else if (actor.IsGuarding) state = profile.guardState;
        }
        if (poseHash != 0 && current.fullPathHash == poseHash && poseState == state && poseDirection == facingDirection) return;
        int hash = string.IsNullOrEmpty(state) ? 0 :
            Animator.StringToHash("Base Layer." + state + "." + Side(VisualDirection(facingDirection)));
        if (hash == 0 || !anim.HasState(0, hash))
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

        poseState = state;
        poseDirection = facingDirection;
        poseHash = hash;
        if (actor.IsStunned && supportsStunnedSpeed) SetFloat("StunnedSpeed", Mathf.Max(.1f, profile.stunnedSpeed));
        anim.Play(hash, 0, 0f);
    }

    private void OnDisable()
    {
        poseIcon?.Hide();
        poseHash = 0;
        if (actionActive) StopAction();
    }

    internal bool Ready
    {
        get
        {
            if (!anim || !anim.isActiveAndEnabled || !anim.runtimeAnimatorController) return false;
            RefreshControllerParameters();
            return anim.layerCount > 0;
        }
    }

    internal bool Supports(int id, AnimatorControllerParameterType type) =>
        Ready && parameters.TryGetValue(id, out var actual) && actual == type;

    internal void SetFloat(string key, float value)
    {
        if (Supports(Animator.StringToHash(key), AnimatorControllerParameterType.Float)) anim.SetFloat(key, value);
    }

    internal void SetBool(string key, bool value)
    {
        if (Supports(Animator.StringToHash(key), AnimatorControllerParameterType.Bool)) anim.SetBool(key, value);
    }

    internal void SetInteger(string key, int value)
    {
        if (Supports(Animator.StringToHash(key), AnimatorControllerParameterType.Int)) anim.SetInteger(key, value);
    }

    internal void SetTrigger(string key)
    {
        if (Supports(Animator.StringToHash(key), AnimatorControllerParameterType.Trigger)) anim.SetTrigger(key);
    }

    internal void ResetTrigger(string key)
    {
        if (Supports(Animator.StringToHash(key), AnimatorControllerParameterType.Trigger)) anim.ResetTrigger(key);
    }

    private Vector2 VisualDirection(Vector2 direction) =>
        ActiveOrientation == OrientationMode.Fixed && direction != Vector2.zero ? Vector2.down : direction;

    private static string Side(Vector2 direction) => direction == Vector2.left ? "Left" :
        direction == Vector2.right ? "Right" : direction == Vector2.up ? "Back" : "Front";

    private void RefreshControllerParameters()
    {
        if (anim == null) return;
        RuntimeAnimatorController controller = anim.runtimeAnimatorController;
        if (parametersCached && cachedController == controller) return;

        cachedController = controller;
        refreshFacing = true;
        supportsCombatIdle = false;
        supportsStunnedSpeed = false;
        parametersCached = true;
        parameters.Clear();
        bool speed = false, jump = false;
        int supportedParameters = 0;
        if (controller != null)
        {
            foreach (AnimatorControllerParameter parameter in anim.parameters)
            {
                if (parameter.name == "StunnedSpeed" && parameter.type == AnimatorControllerParameterType.Float)
                    supportsStunnedSpeed = true;
                if (parameter.name == "CombatIdle" && parameter.type == AnimatorControllerParameterType.Bool)
                    supportsCombatIdle = true;
                parameters[parameter.nameHash] = parameter.type;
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
        supportsJump = jump && speed;
    }

    private void WriteBlendTreeParameters()
    {
        if (!Ready || !supportsDirectionalBlendTrees) return;
        anim.SetFloat(FacingXHash, VisualDirection(facingDirection).x);
        anim.SetFloat(FacingYHash, VisualDirection(facingDirection).y);
        anim.SetFloat(SpeedHash, blendSpeed);
        var data = character != null ? character.characterData : null;
        if (data != null)
            SetFloat("LocomotionRate", Mathf.Max(.05f,
                blendSpeed > .6f ? data.runAnimationSpeed : data.walkAnimationSpeed));
        anim.SetFloat(ActionFacingXHash, VisualDirection(actionFacingDirection).x);
        anim.SetFloat(ActionFacingYHash, VisualDirection(actionFacingDirection).y);
    }

    private static Vector2 ToCardinalDirection(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            return direction.x > 0f ? Vector2.right : Vector2.left;
        return direction.y > 0f ? Vector2.up : Vector2.down;
    }
}
