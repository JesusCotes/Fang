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
    [SerializeField, Min(.1f)] private float atbFillSeconds = 4f;
    [SerializeField, Min(1f)] private float atbReferenceSpeed = 3f;
    [SerializeField] private bool waitWhileSelecting;

    private readonly BattleTurnSequence sequence = new BattleTurnSequence();
    private readonly BattleTimeGauge gauge = new BattleTimeGauge();
    private Coroutine actionRoutine;
    private bool encounterActive, selectingTarget, resolving;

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
        encounterActive = false;
        if (view != null) view.HideTimeGauges();
    }

    public void BeginEncounter()
    {
        StopAction();
        encounterActive = false;
        if (view == null || view.playerData == null || view.enemyData == null ||
            !sequence.StartTimedBattle(new BattleParticipant(view.playerData),
                new[] { new BattleParticipant(view.enemyData) }))
        {
            SetLabel("Faltan datos válidos de combate");
            ShowControls(false, false);
            return;
        }
        encounterActive = true;
        gauge.Initialize(sequence.Player, sequence.Enemies, atbFillSeconds, atbReferenceSpeed);
        view.BuildTimeGauges();
        view.ShowParticipants(sequence.Player, sequence.Enemy);
        PresentReady();
    }

    public void ShowExploration()
    {
        encounterActive = false;
        StopAction();
        gauge.Clear();
        if (view != null) { view.HideTimeGauges(); view.ResetDisplay(); }
        SetLabel("EXPLORACIÓN   /   Acércate al enemigo");
        SetHint("WASD / FLECHAS   •   ACÉRCATE A MAGUS");
        ShowControls(false, false);
    }

    private void Update()
    {
        if (!encounterActive) return;
        if (!resolving)
        {
            bool wasReady = gauge.IsReady(sequence.Player);
            bool waiting = waitWhileSelecting && selectingTarget;
            if (!waiting && Time.deltaTime > 0)
            {
                if (sequence.AdvanceTime(Time.deltaTime, gauge))
                {
                    view.ShowParticipants(sequence.Player, sequence.Enemy);
                    sequence.ClearStatusTicks();
                    if (sequence.State == BattleState.Won || sequence.State == BattleState.Lost)
                    {
                        PresentReady();
                        return;
                    }
                }
            }
            if (!wasReady && gauge.IsReady(sequence.Player)) PresentReady();
            var enemy = gauge.NextEnemy(sequence.Player);
            if (!waiting && Time.deltaTime > 0 && enemy != null && Activate(enemy))
            {
                if (sequence.SkipBrokenTurn())
                {
                    view.ShowParticipants(sequence.Player, sequence.Enemy);
                    PresentReady();
                }
                else if (sequence.BeginAttack(BattleState.EnemyTurn))
                {
                    resolving = true;
                    ShowControls(false, false);
                    SetLabel("MAGUS · ATB LISTO");
                    actionRoutine = StartCoroutine(ResolveAttack(false));
                }
            }
        }
        view.RefreshTimeGauges(gauge, sequence.Player, sequence.Enemy);
        if (resolving || !selectingTarget) return;
        if (Input.GetKeyDown(KeyCode.Escape)) CancelTarget();
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) ConfirmAttack();
    }

    private bool Activate(BattleParticipant actor)
    {
        if (!gauge.Consume(actor)) return false;
        bool active = sequence.ActivateTimedActor(actor);
        view.ShowParticipants(sequence.Player, sequence.Enemy);
        sequence.ClearStatusTicks();
        if (!active) PresentReady();
        return active;
    }

    private void SelectTarget()
    {
        if (!encounterActive || resolving || !gauge.IsReady(sequence.Player)) return;
        selectingTarget = true;
        PresentReady();
    }

    private void CancelTarget()
    {
        if (!selectingTarget || resolving) return;
        selectingTarget = false;
        PresentReady();
    }

    private void ConfirmAttack()
    {
        if (!selectingTarget || resolving || !Activate(sequence.Player) || !sequence.BeginAttack(BattleState.PlayerTurn)) return;
        selectingTarget = false;
        resolving = true;
        ShowControls(false, false);
        actionRoutine = StartCoroutine(ResolveAttack(true));
    }

    private void Defend()
    {
        if (!encounterActive || resolving || selectingTarget || !Activate(sequence.Player) || !sequence.Defend()) return;
        view.ShowParticipants(sequence.Player, sequence.Enemy);
        PresentReady();
    }

    private void PresentReady()
    {
        if (sequence.State == BattleState.Won || sequence.State == BattleState.Lost)
        {
            encounterActive = false;
            selectingTarget = false;
            ShowControls(false, false);
            SetLabel(sequence.State == BattleState.Won ? "VICTORIA" : "DERROTA");
            SetHint("VOLVER AL MAPA PARA CONTINUAR");
            return;
        }
        if (gauge.IsReady(sequence.Player))
        {
            SetLabel(selectingTarget ? $"OBJETIVO   /   {sequence.Enemy.Data.characterName}" : "ATB LISTO   /   ELIGE UNA ACCIÓN");
            SetHint(selectingTarget ? "ENTER / CONFIRMAR   •   ESC / CANCELAR" : "EL RELOJ SIGUE AVANZANDO");
            ShowControls(!selectingTarget, selectingTarget);
        }
        else
        {
            SetLabel(sequence.Player.IsStunned ? "ATURDIDO" : "CARGANDO ATB");
            SetHint("ESPERA A QUE SE LLENE LA BARRA");
            ShowControls(false, false);
        }
    }

    private IEnumerator ResolveAttack(bool playerAttacks)
    {
        if (!playerAttacks) yield return new WaitForSeconds(.3f);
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
        yield return new WaitForSeconds(.35f);
        sequence.FinishAttack();
        actionRoutine = null;
        resolving = false;
        if (encounterActive) PresentReady();
    }

    private void ShowControls(bool actions, bool target)
    {
        SetVisible(attackButton, actions);
        SetVisible(defendButton, actions);
        SetVisible(confirmButton, target);
        SetVisible(cancelButton, target);
        if (targetMarker != null) targetMarker.gameObject.SetActive(target);
    }

    private void LateUpdate()
    {
        if (!selectingTarget || resolving || targetMarker == null || canvasRect == null || sceneCamera == null || enemyTarget == null) return;
        Vector3 screen = sceneCamera.WorldToScreenPoint(enemyTarget.position + Vector3.up * 2.15f);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local))
            targetMarker.anchoredPosition = local;
    }

    private static void SetVisible(Button button, bool visible)
    {
        if (button != null) button.gameObject.SetActive(visible);
    }

    private void SetLabel(string value) { if (turnLabel != null) turnLabel.text = value; }
    private void SetHint(string value) { if (hintLabel != null) hintLabel.text = value; }

    private void StopAction()
    {
        if (actionRoutine != null) StopCoroutine(actionRoutine);
        actionRoutine = null;
        resolving = selectingTarget = false;
        if (motion != null) motion.ResetPose();
    }
}
