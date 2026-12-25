using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class BattleLabTurns : MonoBehaviour
{
    [SerializeField] private BattleLabView view;
    [SerializeField] private Text turnLabel;
    [SerializeField] private Text hintLabel;
    [FormerlySerializedAs("endTurnButton")]
    [SerializeField] private Button attackButton;
    [SerializeField] private Button defendButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private RectTransform targetMarker;
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private Transform enemyTarget;
    [SerializeField] private BattleLabAttackMotion motion;
    [SerializeField, Min(0.1f)] private float enemyTurnDelay = 0.8f;

    private readonly BattleTurnSequence sequence = new BattleTurnSequence();
    private Coroutine actionRoutine;
    private bool encounterActive;
    private bool selectingTarget;

    private void OnEnable()
    {
        if (attackButton != null) attackButton.onClick.AddListener(SelectTarget);
        if (defendButton != null) defendButton.onClick.AddListener(Defend);
        if (confirmButton != null) confirmButton.onClick.AddListener(ConfirmAttack);
        if (cancelButton != null) cancelButton.onClick.AddListener(CancelTarget);
    }

    private void OnDisable()
    {
        if (attackButton != null) attackButton.onClick.RemoveListener(SelectTarget);
        if (defendButton != null) defendButton.onClick.RemoveListener(Defend);
        if (confirmButton != null) confirmButton.onClick.RemoveListener(ConfirmAttack);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelTarget);
        StopAction();
    }

    private void Update()
    {
        if (!selectingTarget) return;
        if (Input.GetKeyDown(KeyCode.Escape)) CancelTarget();
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) ConfirmAttack();
    }

    private void LateUpdate()
    {
        if (!selectingTarget || targetMarker == null || canvasRect == null || sceneCamera == null || enemyTarget == null) return;
        Vector3 screen = sceneCamera.WorldToScreenPoint(enemyTarget.position + Vector3.up * 2.15f);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local))
            targetMarker.anchoredPosition = local;
    }

    public void BeginEncounter()
    {
        StopAction();
        encounterActive = false;
        if (view == null || !sequence.StartBattle(view.playerData, view.enemyData))
        {
            SetLabel("Faltan datos válidos de combate");
            ShowControls(false, false);
            return;
        }
        encounterActive = true;
        view.ShowParticipants(sequence.Player, sequence.Enemy);
        PresentTurn();
    }

    public void ShowExploration()
    {
        encounterActive = false;
        StopAction();
        if (view != null) view.ResetDisplay();
        SetLabel("EXPLORACIÓN   /   Acércate al enemigo");
        SetHint("WASD / FLECHAS   •   ACÉRCATE A MAGUS");
        ShowControls(false, false);
    }

    private void SelectTarget()
    {
        if (!encounterActive || sequence.State != BattleState.PlayerTurn || sequence.Enemy.IsDefeated) return;
        selectingTarget = true;
        ShowControls(false, true);
        SetLabel($"OBJETIVO   /   {sequence.Enemy.Data.characterName}");
        SetHint("ENTER / CONFIRMAR   •   ESC / CANCELAR");
    }

    private void CancelTarget()
    {
        if (!selectingTarget) return;
        PresentTurn();
    }

    private void ConfirmAttack()
    {
        if (!selectingTarget || !encounterActive || !sequence.BeginAttack(BattleState.PlayerTurn)) return;
        ShowControls(false, false);
        actionRoutine = StartCoroutine(ResolveAttack(true));
    }

    private void Defend()
    {
        if (!encounterActive || selectingTarget || !sequence.Defend()) return;
        view.ShowParticipants(sequence.Player, sequence.Enemy);
        PresentTurn();
    }

    private void PresentTurn()
    {
        if (sequence.State == BattleState.Won || sequence.State == BattleState.Lost)
        {
            encounterActive = false;
            ShowControls(false, false);
            SetLabel(sequence.State == BattleState.Won ? "VICTORIA" : "DERROTA");
            SetHint("VOLVER AL MAPA PARA CONTINUAR");
            return;
        }

        bool playerTurn = sequence.State == BattleState.PlayerTurn;
        string actor = playerTurn ? sequence.Player.Data.characterName : sequence.Enemy.Data.characterName;
        SetLabel($"RONDA {sequence.Round}   /   TURNO DE {actor.ToUpperInvariant()}");
        SetHint(playerTurn ? "ELIGE UNA ACCIÓN" : "TURNO ENEMIGO");
        ShowControls(playerTurn, false);
        if (!playerTurn && sequence.BeginAttack(BattleState.EnemyTurn))
            actionRoutine = StartCoroutine(ResolveAttack(false));
    }

    private IEnumerator ResolveAttack(bool playerAttacks)
    {
        if (!playerAttacks) yield return new WaitForSeconds(enemyTurnDelay);
        string actor = playerAttacks ? sequence.Player.Data.characterName : sequence.Enemy.Data.characterName;
        SetLabel($"{actor} ataca");
        SetHint("COMBATE EN CURSO");
        System.Action impact = () =>
        {
            float damage = sequence.ApplyAttack();
            view.ShowParticipants(sequence.Player, sequence.Enemy);
            SetLabel($"{actor} causa {damage:0.##} de daño");
        };
        if (motion != null) yield return motion.Play(playerAttacks, impact);
        else impact();
        yield return new WaitForSeconds(0.35f);
        sequence.FinishAttack();
        actionRoutine = null;
        if (encounterActive) PresentTurn();
    }

    private void ShowControls(bool actions, bool target)
    {
        selectingTarget = target;
        SetVisible(attackButton, actions);
        SetVisible(defendButton, actions);
        SetVisible(confirmButton, target);
        SetVisible(cancelButton, target);
        if (targetMarker != null) targetMarker.gameObject.SetActive(target);
    }

    private static void SetVisible(Button button, bool visible)
    {
        if (button != null) button.gameObject.SetActive(visible);
    }

    private void SetLabel(string value)
    {
        if (turnLabel != null) turnLabel.text = value;
    }

    private void SetHint(string value)
    {
        if (hintLabel != null) hintLabel.text = value;
    }

    private void StopAction()
    {
        if (actionRoutine != null) StopCoroutine(actionRoutine);
        actionRoutine = null;
        if (motion != null) motion.ResetPose();
    }
}
