using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

[DefaultExecutionOrder(10000)]
public class WorldBattleHud : MonoBehaviour
{
    public enum Page { Positioning, Actions, Abilities, Items, Target, Waiting, Won, Lost }

    private BattleManager manager;
    [SerializeField] private FangBattleGroupView compactGroup;
    [SerializeField] private Text status;
    [SerializeField] private TextMeshProUGUI actionCaption;
    [SerializeField] private Text switchHint;
    [SerializeField] private Text emptyListLabel;
    [SerializeField] private RectTransform controls;
    [SerializeField] private RectTransform comboPanel;
    [SerializeField] private Image[] comboPips;
    [SerializeField] private Image[] comboCenters;
    private int lastCombo = -1;
    [SerializeField] private Text comboLabel;
    private BaseCharacter frontTarget;
    private Page currentPage;
    private Page? renderedPage;
    private bool renderedTargetCycle;
    private int listPage;
    private bool focusPending;
    private bool pointerFocusPending;
    [SerializeField] private FangCombatPanel abilitiesPanel, itemsPanel, targetPanel, resultPanel, waitingPanel;
    [SerializeField] private FangCombatPanel atbPrefab, staminaPrefab, elementPrefab, timingPrefab;
    private FangCombatPanel activePanel;
    private FangCombatPanel timing;
    private readonly List<ActorCard> actorCards = new List<ActorCard>();
    private RectTransform parryPanel;
    [SerializeField] private RectTransform environmentMarker;
    private Text parryLabel;
    private int parryCue;

    private sealed class ActorCard
    {
        public BattleParticipant Actor;
        public bool IsFriendly;
        public BattleTargetHighlight Highlight;
        public BaseCharacter Character;
        public SpriteRenderer Sprite;
        public RectTransform TimeRoot, TimeFill;
        public RectTransform StaminaRoot, StaminaFill;
        public RectTransform ElementRoot;
        public Text ElementLabel;
        public Image TimeImage;
        public Image StaminaImage;
        public Text TimeLabel;
        public Text StaminaLabel;
        public int GaugeState = -1;
        public float LastProgress = -1;
    }

    [SerializeField] private Button[] mainActions;

    public static WorldBattleHud Create(BattleManager owner)
    {
        var prefab = Resources.Load<WorldBattleHud>("UI/FangTheme/Prefabs/BattleHUD");
        var hud = Instantiate(prefab, owner.transform, false);
        hud.name = "Battle HUD";
        hud.manager = owner;
        hud.controls.gameObject.AddComponent<FangUiAccess>();
        hud.comboPanel.gameObject.AddComponent<FangUiAccess>();
        FangUiSizing.Menu(hud.controls, hud.mainActions);
        if (FangUiSizing.Scale < 1) hud.comboPanel.localScale = Vector3.one * 1.24f;
        hud.compactGroup.Bind(owner);
        hud.abilitiesPanel = hud.Spawn(hud.abilitiesPanel);
        hud.itemsPanel = hud.Spawn(hud.itemsPanel);
        hud.targetPanel = hud.Spawn(hud.targetPanel);
        hud.resultPanel = hud.Spawn(hud.resultPanel);
        hud.waitingPanel = hud.Spawn(hud.waitingPanel);
        foreach (var button in hud.mainActions)
            button.GetComponent<FangUiButtonFocus>().Configure(underlineOnly: true);
        hud.mainActions[0].onClick.AddListener(owner.SelectAttack);
        hud.mainActions[1].onClick.AddListener(owner.OpenAbilities);
        hud.mainActions[2].onClick.AddListener(owner.OpenItems);
        hud.mainActions[3].onClick.AddListener(owner.Defend);
        if (EventSystem.current == null)
        {
            var events = new GameObject("Battle EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            events.transform.SetParent(hud.transform, false);
        }
        return hud;
    }

    public void BuildTimeGauges(IReadOnlyList<BattleParticipant> participants)
    {
        foreach (var card in actorCards)
        {
            card.Highlight?.Dispose();
            if (card.TimeRoot != null) Destroy(card.TimeRoot.gameObject);
            if (card.StaminaRoot != null) Destroy(card.StaminaRoot.gameObject);
            if (card.ElementRoot != null) Destroy(card.ElementRoot.gameObject);
        }
        actorCards.Clear();
        while (comboPips.Length < manager.ComboCapacity)
        {
            int n = comboPips.Length;
            var pip = Instantiate(comboPips[n-1], comboPanel, false);
            pip.rectTransform.anchoredPosition += Vector2.right * 9;
            Array.Resize(ref comboPips, n+1);
            Array.Resize(ref comboCenters, n+1);
            comboPips[n] = pip;
            comboCenters[n] = pip.transform.GetChild(0).GetComponent<Image>();
        }
        lastCombo = -1;
        compactGroup?.Rebuild(participants);
        if (participants == null) return;
        foreach (var actor in participants)
        {
            var character = manager.CharacterFor(actor);
            if (character == null) continue;
            bool ally = manager.IsFriendly(character);
            var time = Spawn(atbPrefab);
            var stamina = actor.MaxStamina > 0 ? Spawn(staminaPrefab) : null;
            var element = Spawn(elementPrefab);
            time.title.gameObject.SetActive(false);
            if (stamina != null) stamina.title.gameObject.SetActive(false);
            actorCards.Add(new ActorCard { Actor = actor, IsFriendly = ally, Character = character,
                Sprite = character.GetComponentInChildren<SpriteRenderer>(),
                TimeRoot = time.Rect, TimeFill = time.fill.rectTransform, TimeImage = time.fill, TimeLabel = time.title,
                StaminaRoot = stamina?.Rect, StaminaFill = stamina?.fill.rectTransform,
                StaminaImage = stamina?.fill, StaminaLabel = stamina?.title,
                ElementRoot = element.Rect, ElementLabel = element.title });
        }
        RefreshTimeGauges();
    }

    private FangCombatPanel Spawn(FangCombatPanel prefab)
    {
        var panel = Instantiate(prefab, transform, false);
        if (panel.Rect.anchorMin.y == 0)
        {
            panel.gameObject.AddComponent<FangUiAccess>();
            if (panel.buttons != null && panel.buttons.Length == 1 && panel.buttons[0].transform == panel.transform)
                panel.Rect.sizeDelta = new Vector2(panel.Rect.sizeDelta.x, Mathf.Max(panel.Rect.sizeDelta.y, FangUiSizing.HitHeight));
            else FangUiSizing.Menu(panel.Rect, panel.buttons);
        }
        panel.gameObject.SetActive(false);
        if (panel.buttons != null)
            foreach (var button in panel.buttons)
                button.GetComponent<FangUiButtonFocus>()?.Configure(underlineOnly: true);
        return panel;
    }

    public void RefreshTimeGauges()
    {
        if (manager == null) return;
        compactGroup?.Update(currentPage, frontTarget);
        BattleParticipant inspected = null;
        bool inspect = currentPage == Page.Target || currentPage == Page.Actions ||
            currentPage == Page.Abilities || currentPage == Page.Items;
        if (inspect && frontTarget != null && (currentPage == Page.Target ||
            (!manager.IsFriendly(frontTarget) && manager.ShowEnemyInspection)))
            foreach (var card in actorCards)
                if (card.Character == frontTarget) { inspected = card.Actor; break; }
        compactGroup?.SetTarget(inspected, inspected != null, currentPage == Page.Target);
        if (comboPips != null && lastCombo != manager.ComboPoints)
        {
            lastCombo = manager.ComboPoints;
            for (int i = 0; i < comboPips.Length; i++)
            {
                comboPips[i].gameObject.SetActive(i < manager.ComboCapacity);
                comboCenters[i].color = i < lastCombo ? FangUiCanvas.Theme.gold : new Color32(15, 24, 32, 255);
            }
        }
        foreach (var card in actorCards)
        {
            var actor = card.Actor;
            if (card.StaminaFill != null)
            {
                card.StaminaFill.anchorMax = new Vector2(actor.MaxStamina > 0 ? Mathf.Clamp01(actor.Stamina / actor.MaxStamina) : 0, 1);
                card.StaminaImage.color = actor.IsBroken ? new Color(1f, .35f, .18f) : new Color(.95f, .68f, .22f);
                card.StaminaLabel.gameObject.SetActive(actor.IsBroken);
            }
            bool ready = manager.TimeGauge.IsReady(actor);
            bool acting = manager.state == BattleState.PlayerTurn && manager.CommandingCharacter == card.Character;
            float progress = actor.IsDefeated ? 0 : manager.TimeGauge.Progress(actor);
            if (card.LastProgress != progress)
            {
                card.LastProgress = progress;
                card.TimeFill.anchorMax = new Vector2(progress, 1);
            }
            int gaugeState = actor.IsDefeated ? 3 : actor.IsStunned ? 2 : acting ? 4 : ready ? 1 :
                actor.HasStatus(BattleEffect.Slow) ? 5 : 0;
            if (card.GaugeState != gaugeState)
            {
                card.GaugeState = gaugeState;
                card.TimeImage.color = gaugeState == 3 ? Color.gray :
                    gaugeState == 2 ? new Color(.65f, .55f, .3f) :
                    gaugeState == 4 ? new Color(.3f, .86f, 1f) :
                    gaugeState == 5 ? new Color(.37f, .51f, 1f) :
                    gaugeState == 1 ? new Color(.45f, .9f, 1f) : new Color(.26f, .72f, .84f);
                card.TimeLabel.text = gaugeState == 3 ? "KO" : gaugeState == 2 ? "ATURDIDO" :
                    gaugeState == 4 ? "EN TURNO" : gaugeState == 1 ? "ATB LISTO" : "";
                card.TimeLabel.gameObject.SetActive(gaugeState == 2 || gaugeState == 3);
            }
        }
    }

    // 0 oculto, 1 aviso, 2 ventana activa, 3 intento adelantado.
    public void SetParryCue(int cue)
    {
        if (parryCue == cue) return;
        parryCue = cue;
        if (cue == 0)
        {
            if (parryPanel != null) parryPanel.gameObject.SetActive(false);
            return;
        }
        if (parryPanel == null)
        {
            timing = Spawn(timingPrefab);
            parryPanel = timing.Rect;
            parryLabel = timing.title;
            timing.buttons[0].onClick.AddListener(manager.TryCombatTiming);
        }
        parryPanel.gameObject.SetActive(true);
        timing.buttons[0].targetGraphic.color = cue == 2 ? timing.ready : FangUiCanvas.Theme.SurfaceColor;
        parryLabel.text = cue == 2 ? "¡PARRY! · Espacio" : cue == 3 ? "Demasiado pronto" : "Prepárate · Parry";
    }

    public void SetTimedHitCue(bool visible)
    {
        SetParryCue(visible ? 2 : 0);
        if (visible && parryLabel != null) parryLabel.text = "¡Golpe doble! · Espacio";
    }

    public void Show(Page page, string message, BaseCharacter player, BaseCharacter enemy, bool guarding)
    {
        bool pageChanged = renderedPage != page;
        bool reuseTargetButtons = renderedPage == Page.Target && page == Page.Target &&
            renderedTargetCycle == manager.CanCycle;
        if (currentPage != page) listPage = 0;
        currentPage = page;
        var next = page == Page.Actions ? null : page == Page.Abilities ? abilitiesPanel :
            page == Page.Items ? itemsPanel : page == Page.Target ? targetPanel :
            page == Page.Won || page == Page.Lost ? resultPanel : waitingPanel;
        if (activePanel != null && activePanel != next) activePanel.gameObject.SetActive(false);
        activePanel = next;
        bool visible = manager.state != BattleState.Busy;
        controls.gameObject.SetActive(visible && next == null);
        if (next != null) next.gameObject.SetActive(visible);
        if (visible && pageChanged && (page == Page.Actions || page == Page.Items ||
            page == Page.Abilities || page == Page.Target))
        {
            var menu = next != null ? next.gameObject : controls.gameObject;
            if (menu.TryGetComponent<FangUiMotion>(out var motion)) motion.MenuTransition();
        }
        var heading = next != null ? next.title : status;
        comboPanel.gameObject.SetActive(manager.state != BattleState.Busy &&
            page != Page.Target && page != Page.Won && page != Page.Lost);
        heading.text = page == Page.Actions && manager.CommandingCharacter != null
            ? manager.CommandingCharacter.characterData.characterName + " · Elige acción" : message;
        BringTargetToFront(page == Page.Target || page == Page.Actions || page == Page.Abilities || page == Page.Items ? enemy : null);
        RefreshTimeGauges();
        // Cambiar el objetivo o recibir un pulso no debe reiniciar el foco del menú.
        if (reuseTargetButtons) return;
        renderedPage = page;
        renderedTargetCycle = page == Page.Target && manager.CanCycle;
        switch (page)
        {
            case Page.Abilities:
            case Page.Items: BuildList(); break;
            case Page.Target:
                Bind(0, "Confirmar", manager.ConfirmAttack);
                Bind(1, "Volver", manager.CancelAttack);
                break;
            case Page.Won: Bind(0, "Continuar", manager.ContinueAfterVictory); break;
            case Page.Lost:
                if (SaveService.HasSave) Bind(0, "Cargar partida", manager.LoadLastSave);
                else
                {
                    heading.text = "DERROTA · No hay una partida guardada";
                    Bind(0, "Salir del juego", manager.ExitAfterDefeat);
                }
                break;
        }
        if (pageChanged) RequestMenuFocus();
    }

    private void BringTargetToFront(BaseCharacter target)
    {
        frontTarget = target;
    }

    private void BuildList()
    {
        bool abilities = currentPage == Page.Abilities;
        var skills = manager.Abilities;
        var items = manager.Items;
        int count = abilities ? (skills?.Count ?? 0) : items.Count;
        int pages = Mathf.Max(1, (count + 3) / 4);
        listPage = Mathf.Clamp(listPage, 0, pages - 1);
        activePanel.FitRows(count - listPage * 4);
        activePanel.empty.text = abilities ? "Sin habilidades" : "Sin objetos";
        activePanel.empty.gameObject.SetActive(count == 0);
        for (int i = 0; i < 4; i++)
            activePanel.buttons[i].gameObject.SetActive(listPage * 4 + i < count);
        for (int i = 0; i < 4 && listPage * 4 + i < count; i++)
        {
            int index = listPage * 4 + i;
            if (abilities)
            {
                var ability = skills[index];
                if (ability != null)
                    Bind(i, manager.AbilityButtonLabel(ability), () => manager.SelectAbility(ability), manager.CanSelectAbility(ability));
                else activePanel.buttons[i].gameObject.SetActive(false);
            }
            else
            {
                var item = items[index];
                Bind(i, $"{item.displayName} × {manager.ItemCount(item)}", () => manager.SelectItem(item));
            }
        }
        Bind(4, "Anterior", () => ChangeListPage(-1), listPage > 0);
        Bind(5, "Volver", manager.BackToActions);
        Bind(6, "Siguiente", () => ChangeListPage(1), listPage + 1 < pages);
        activePanel.buttons[4].gameObject.SetActive(pages > 1);
        activePanel.buttons[6].gameObject.SetActive(pages > 1);
    }

    private void ChangeListPage(int delta)
    {
        listPage += delta;
        BuildList();
        if (activePanel.TryGetComponent<FangUiMotion>(out var motion)) motion.MenuTransition();
        RequestMenuFocus();
    }

    private void RequestMenuFocus()
    {
        focusPending = true;
        pointerFocusPending = Input.GetMouseButtonDown(0) || Input.GetMouseButtonUp(0) || Input.touchCount > 0;
    }

    private void Update()
    {
        if (controls == null || EventSystem.current == null) return;
        // Recuperar el foco al volver al teclado después de usar el cursor.
        if (!focusPending && currentPage != Page.Target && EventSystem.current.currentSelectedGameObject == null &&
            (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > .6f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > .6f ||
             Input.GetButtonDown("Submit")))
        {
            focusPending = true;
            pointerFocusPending = false;
        }
        if (!focusPending) return;
        focusPending = false;
        var events = EventSystem.current;
        // En objetivos las direcciones cambian el personaje y Enter confirma.
        // Los botones siguen disponibles para el ratón.
        if (currentPage == Page.Target || pointerFocusPending)
        {
            pointerFocusPending = false;
            events.SetSelectedGameObject(null);
            return;
        }
        if (currentPage == Page.Actions)
        {
            FangUiCanvas.Focus(mainActions[0]);
            return;
        }
        if (activePanel == null || activePanel.buttons == null) return;
        foreach (var button in activePanel.buttons)
        {
            if (!button.isActiveAndEnabled || !button.IsInteractable()) continue;
            events.SetSelectedGameObject(button.gameObject);
            return;
        }
        events.SetSelectedGameObject(null);
    }

    private void Bind(int index, string title, UnityEngine.Events.UnityAction callback, bool enabled = true)
    {
        var button = activePanel.buttons[index];
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(callback);
        button.interactable = enabled;
        var label = button.GetComponentInChildren<Text>(true);
        label.text = title;
        label.color = enabled ? FangUiCanvas.Theme.text : FangUiCanvas.Theme.muted;
        if (currentPage == Page.Target) button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private void OnDestroy()
    {
        foreach (var card in actorCards) card.Highlight?.Dispose();
    }

    private readonly List<Rect> occupiedCards = new List<Rect>();
    private readonly List<ProjectedActor> projectedActors = new List<ProjectedActor>();
    private readonly Vector3[] corners = new Vector3[4];

    private struct ProjectedActor
    {
        public ActorCard Card;
        public Rect Bounds;
    }

    private void LateUpdate()
    {
        // Durante la ejecución de una acción, las animaciones quedan despejadas.
        // El HUD de parry y los avisos de impacto se gestionan por separado.
        bool hideCombatantUI = manager != null && manager.state == BattleState.Busy;
        foreach (var card in actorCards)
        {
            bool selected = manager != null && manager.IsTargetHighlighted(card.Character);
            bool active = manager != null && manager.state == BattleState.PlayerTurn && manager.CommandingCharacter == card.Character;
            bool inspected = manager != null && manager.ShowEnemyInspection && currentPage == Page.Actions &&
                !card.IsFriendly && frontTarget == card.Character;
            bool show = !hideCombatantUI && (selected || active || inspected);
            if (show && card.Highlight == null) card.Highlight = new BattleTargetHighlight(manager.transform);
            card.Highlight?.Update(card.Sprite, card.Character, show,
                active && !selected ? FangUiCanvas.Theme.focus : FangUiCanvas.Theme.gold, selected);
        }
        if (hideCombatantUI)
        {
            foreach (var card in actorCards)
            {
                SetCardVisible(card, false);
                card.ElementRoot.gameObject.SetActive(false);
            }
            if (environmentMarker != null) environmentMarker.gameObject.SetActive(false);
            return;
        }
        var camera = Camera.main;
        UpdateEnvironmentMarker(camera);
        if (camera == null)
        {
            foreach (var card in actorCards) { SetCardVisible(card, false); card.ElementRoot.gameObject.SetActive(false); }
            return;
        }
        if (actorCards.Count == 0) return;
        var canvasRect = (RectTransform)transform;
        Rect screen = canvasRect.rect;
        occupiedCards.Clear();
        projectedActors.Clear();
        ReservePanel(canvasRect, activePanel != null ? activePanel.Rect : controls);
        if (comboPanel != null) ReservePanel(canvasRect, comboPanel);
        if (parryPanel != null && parryPanel.gameObject.activeSelf) ReservePanel(canvasRect, parryPanel);
        foreach (var card in actorCards)
        {
            var actor = card.Actor;
            string label = BattleElementNames.Name(actor.ElementAura);
            if (actor.HasStatus(BattleEffect.Burn)) label += (label.Length > 0 ? " · " : "") + "Quemadura";
            if (actor.HasStatus(BattleEffect.AccuracyDown)) label += (label.Length > 0 ? " · " : "") + "Precisión ↓";
            string terrainLabel = "";
            if (actor.OnFireTerrain) terrainLabel += "Fuego";
            if (actor.InSteamTerrain) terrainLabel += (terrainLabel.Length > 0 ? " · " : "") + "Vapor";
            if (actor.OnMudTerrain) terrainLabel += (terrainLabel.Length > 0 ? " · " : "") + "Barro";
            bool hasTerrain = terrainLabel.Length > 0;
            if (hasTerrain) label += (label.Length > 0 ? "\n" : "") + terrainLabel;
            bool visible = (card.IsFriendly || manager.ShowEnemyCombatantUI) && label.Length > 0 && !actor.IsDefeated && card.Character != null && card.Character.gameObject.activeInHierarchy &&
                TryProjectBounds(camera, canvasRect, card, out var elementBounds) && elementBounds.Overlaps(screen);
            card.ElementRoot.gameObject.SetActive(visible);
            if (!visible) continue;
            TryProjectBounds(camera, canvasRect, card, out var bounds);
            card.ElementLabel.text = label;
            card.ElementRoot.sizeDelta = new Vector2(hasTerrain ? 200 : 172, label.Contains("\n") ? 48 : 36);
            ((RectTransform)card.ElementLabel.transform).sizeDelta = card.ElementRoot.sizeDelta - new Vector2(4, 2);
            card.ElementLabel.color = hasTerrain ? new Color(.65f, .9f, 1f) : new Color(.95f, .85f, .65f);
        }
        foreach (var card in actorCards)
        {
            if (card.Character == null || !card.Character.gameObject.activeInHierarchy)
            {
                SetCardVisible(card, false);
                continue;
            }
            if (manager != null && manager.ActionVisualActor == card.Character)
            {
                SetCardVisible(card, false);
                continue;
            }
            if (!TryProjectBounds(camera, canvasRect, card, out Rect bounds) || !bounds.Overlaps(screen))
            {
                SetCardVisible(card, false);
                continue;
            }
            if (!card.IsFriendly && !manager.ShowEnemyCombatantUI)
            {
                card.TimeRoot.gameObject.SetActive(false);
                if (!manager.ShowEnemyStamina || card.StaminaRoot == null || card.Actor.IsDefeated)
                {
                    SetVisible(card.StaminaRoot, false);
                    continue;
                }
            }
            projectedActors.Add(new ProjectedActor { Card = card, Bounds = bounds });
        }
        // Coloca primero las barras bajo los pies de todos los personajes.
        foreach (var actor in projectedActors)
        {
            var card = actor.Card;
            bool showCard = card.IsFriendly || manager.ShowEnemyCombatantUI;
            bool showStamina = (card.IsFriendly ? manager.ShowPartyStamina : manager.ShowEnemyStamina) &&
                card.StaminaRoot != null && !card.Actor.IsDefeated;
            if (!showCard)
            {
                if (showStamina && actor.Bounds.yMin - 28 > screen.yMin)
                {
                    Vector2 p = ClampToScreen(new Vector2(actor.Bounds.center.x, actor.Bounds.yMin - 16) + staminaPrefab.Rect.anchoredPosition, card.StaminaRoot.sizeDelta, screen);
                    card.StaminaRoot.anchoredPosition = p;
                    SetVisible(card.StaminaRoot, true);
                    occupiedCards.Add(new Rect(p - card.StaminaRoot.sizeDelta * .5f, card.StaminaRoot.sizeDelta));
                }
                else SetVisible(card.StaminaRoot, false);
                continue;
            }
            Vector2 size = card.TimeRoot.sizeDelta;
            Vector2 preferred = new Vector2(actor.Bounds.center.x, actor.Bounds.yMin - 4 - size.y * .5f) + atbPrefab.Rect.anchoredPosition;
            // Si los pies están fuera de pantalla no se muestra una barra sobre el personaje.
            if (preferred.y - size.y * .5f < screen.yMin + 2)
            {
                card.TimeRoot.gameObject.SetActive(false);
                SetVisible(card.StaminaRoot, false);
                continue;
            }
            Vector2 position = ClampToScreen(preferred, size, screen);
            card.TimeRoot.anchoredPosition = position;
            card.TimeRoot.gameObject.SetActive(true);
            // La etiqueta de ATB ocupa espacio debajo de su barra cuando está lista.
            float staminaOffset = card.TimeLabel.gameObject.activeSelf ? 32f : 14f;
            if (showStamina && position.y - staminaOffset - 16 > screen.yMin)
            {
                Vector2 staminaPosition = ClampToScreen(position + new Vector2(0, -staminaOffset) + staminaPrefab.Rect.anchoredPosition, card.StaminaRoot.sizeDelta, screen);
                card.StaminaRoot.anchoredPosition = staminaPosition;
                SetVisible(card.StaminaRoot, true);
                var staminaBounds = card.StaminaRoot.sizeDelta;
                if (card.StaminaLabel.gameObject.activeSelf) staminaBounds.y += 8;
                occupiedCards.Add(new Rect(staminaPosition - staminaBounds * .5f, staminaBounds));
            }
            else SetVisible(card.StaminaRoot, false);
            float visibleHeight = card.TimeLabel.gameObject.activeSelf ? size.y : 12;
            occupiedCards.Add(new Rect(position.x - size.x * .5f, position.y + size.y * .5f - visibleHeight,
                size.x, visibleHeight));
        }
        // Los indicadores se colocan después de las barras para evitar cubrir el ATB.
        foreach (var card in actorCards)
        {
            if (!card.ElementRoot.gameObject.activeSelf || card.Character == null ||
                !TryProjectBounds(camera, canvasRect, card, out Rect bounds)) continue;
            Vector2 size = card.ElementRoot.sizeDelta;
            Vector2 position = FindIndicatorPosition(bounds, size, screen);
            card.ElementRoot.anchoredPosition = position;
            occupiedCards.Add(new Rect(position - size * .5f, size));
        }
    }

    private void UpdateEnvironmentMarker(Camera camera)
    {
        if (environmentMarker == null) return;
        var element = manager != null ? manager.HighlightedEnvironment : null;
        if (camera == null || element == null)
        {
            environmentMarker.gameObject.SetActive(false);
            return;
        }
        Vector3 screenPoint = camera.WorldToScreenPoint(element.transform.position);
        var canvas = (RectTransform)transform;
        if (screenPoint.z <= 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screenPoint, null, out Vector2 point) ||
            !canvas.rect.Contains(point))
        {
            environmentMarker.gameObject.SetActive(false);
            return;
        }
        point.y += 30;
        environmentMarker.anchoredPosition = ClampToScreen(point, environmentMarker.sizeDelta, canvas.rect);
        environmentMarker.SetAsLastSibling();
        environmentMarker.gameObject.SetActive(true);
    }

    private static void SetCardVisible(ActorCard card, bool visible)
    {
        card.TimeRoot.gameObject.SetActive(visible);
        if (card.StaminaRoot != null) card.StaminaRoot.gameObject.SetActive(visible);
    }

    private static void SetVisible(RectTransform rect, bool visible)
    {
        if (rect != null && rect.gameObject.activeSelf != visible) rect.gameObject.SetActive(visible);
    }

    private static bool TryProjectBounds(Camera camera, RectTransform canvas, ActorCard card, out Rect result)
    {
        Bounds bounds = card.Sprite != null ? card.Sprite.bounds :
            new Bounds(card.Character.transform.position + Vector3.up, new Vector3(1, 2, 0));
        Vector3 min = bounds.min, max = bounds.max;
        Vector2 localMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 localMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int x = 0; x < 2; x++)
        for (int y = 0; y < 2; y++)
        {
            Vector3 world = new Vector3(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, bounds.center.z);
            Vector3 projected = camera.WorldToScreenPoint(world);
            if (projected.z <= 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, projected, null, out Vector2 local))
            {
                result = default;
                return false;
            }
            localMin = Vector2.Min(localMin, local);
            localMax = Vector2.Max(localMax, local);
        }
        result = Rect.MinMaxRect(localMin.x, localMin.y, localMax.x, localMax.y);
        return result.width > 0 && result.height > 0;
    }

    private void ReservePanel(RectTransform canvasRect, RectTransform panel)
    {
        if (panel == null || !panel.gameObject.activeInHierarchy) return;
        panel.GetWorldCorners(corners);
        Vector3 min = canvasRect.InverseTransformPoint(corners[0]);
        Vector3 max = canvasRect.InverseTransformPoint(corners[2]);
        occupiedCards.Add(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
    }

    private Vector2 FindIndicatorPosition(Rect bounds, Vector2 size, Rect screen)
    {
        Vector2 preferred = new Vector2(bounds.xMax + size.x * .5f + 4, bounds.center.y);
        Vector2[] candidates = { preferred,
            new Vector2(bounds.xMin - size.x * .5f - 4, bounds.center.y),
            new Vector2(bounds.center.x, bounds.yMax + size.y * .5f + 4),
            new Vector2(bounds.center.x, bounds.yMin - size.y * .5f - 30),
            preferred + Vector2.up * size.y, preferred + Vector2.down * size.y };
        Vector2 best = preferred;
        float bestCost = float.PositiveInfinity;
        foreach (var candidate in candidates)
        {
            Vector2 point = ClampToScreen(candidate + elementPrefab.Rect.anchoredPosition, size, screen);
            var rect = new Rect(point - size * .5f, size);
            float overlap = 0;
            foreach (var used in occupiedCards) overlap += OverlapArea(rect, used);
            foreach (var actor in projectedActors) overlap += OverlapArea(rect, actor.Bounds);
            float cost = overlap * 100 + (point - preferred).sqrMagnitude;
            if (cost < bestCost) { bestCost = cost; best = point; }
        }
        return best;
    }

    private static float OverlapArea(Rect a, Rect b)
    {
        return Mathf.Max(0, Mathf.Min(a.xMax + 3, b.xMax) - Mathf.Max(a.xMin - 3, b.xMin)) *
            Mathf.Max(0, Mathf.Min(a.yMax + 3, b.yMax) - Mathf.Max(a.yMin - 3, b.yMin));
    }

    private static Vector2 ClampToScreen(Vector2 point, Vector2 size, Rect screen)
    {
        float halfWidth = Mathf.Min(size.x * .5f + 3, screen.width * .5f);
        float halfHeight = Mathf.Min(size.y * .5f + 3, screen.height * .5f);
        return new Vector2(
            Mathf.Clamp(point.x, screen.xMin + halfWidth, screen.xMax - halfWidth),
            Mathf.Clamp(point.y, screen.yMin + halfHeight, screen.yMax - halfHeight));
    }


}
