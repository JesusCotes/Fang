using UnityEngine;

// Añadir al estado Idle y asignar BlinkTime como Motion Time.
// Los clips direccionales empiezan abiertos y cierran los ojos en la segunda mitad.
public sealed class IdleBlink : StateMachineBehaviour
{
    public bool enableBlinking = true;
    [Min(.05f)] public float minBlinkDelay = 2f;
    [Min(.05f)] public float maxBlinkDelay = 6f;
    [Min(.01f)] public float blinkDuration = .12f;
    [Range(0, 100)] public int doubleBlinkChance = 15;
    [Min(.01f)] public float doubleBlinkInterval = .15f;
    [Range(0f, .99f)] public float closedFrameTime = .75f;

    private enum Phase { Waiting, First, Gap, Second }
    private static readonly int BlinkTime = Animator.StringToHash("BlinkTime");
    private static readonly System.Random RandomBlink = new System.Random();
    private Phase phase;
    private float remaining;
    private BaseCharacter character;
    private bool hasBlinkTime;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        hasBlinkTime = System.Array.Exists(animator.parameters,
            p => p.nameHash == BlinkTime && p.type == AnimatorControllerParameterType.Float);
        if (!hasBlinkTime) return;
        character = animator.GetComponent<BaseCharacter>();
        WaitOpen(animator);
    }

    private void WaitOpen(Animator animator)
    {
        phase = Phase.Waiting;
        remaining = Mathf.Lerp(minBlinkDelay, Mathf.Max(minBlinkDelay, maxBlinkDelay),
            (float)RandomBlink.NextDouble());
        animator.SetFloat(BlinkTime, 0f);
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!hasBlinkTime) return;
        if (!enableBlinking || animator.IsInTransition(layerIndex) ||
            (character && character.characterState != CharacterState.Exploration))
        {
            if (phase != Phase.Waiting) WaitOpen(animator);
            return;
        }

        remaining -= Time.deltaTime;
        if (remaining > 0f) return;
        if (phase == Phase.Waiting || phase == Phase.Gap)
        {
            phase = phase == Phase.Gap ? Phase.Second : Phase.First;
            animator.SetFloat(BlinkTime, closedFrameTime);
            remaining = blinkDuration;
        }
        else if (phase == Phase.First && RandomBlink.Next(100) < doubleBlinkChance)
        {
            phase = Phase.Gap;
            animator.SetFloat(BlinkTime, 0f);
            remaining = doubleBlinkInterval;
        }
        else WaitOpen(animator);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (hasBlinkTime) animator.SetFloat(BlinkTime, 0f);
    }
}
