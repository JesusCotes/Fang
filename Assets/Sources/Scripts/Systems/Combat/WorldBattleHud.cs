using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(10000)]
public class WorldBattleHud : MonoBehaviour
{
    public enum Page { Positioning, Actions, Abilities, Items, Target, Waiting, Won, Lost, Environment, EnvironmentConfirm }

    private BattleManager manager;
    private Font font;
    private Text status;
    private Text switchHint;
    private RectTransform controls;
    private RectTransform comboPanel, comboFill;
    private Text comboLabel;
    private BaseCharacter frontTarget;
    private Page currentPage;
    private Page? renderedPage;
    private bool renderedTargetCycle;
    private int listPage;
    private bool focusPending;
    private readonly List<ActorCard> actorCards = new List<ActorCard>();
    private RectTransform parryPanel;
    private RectTransform environmentMarker;
    private Text parryLabel;
    private int parryCue;

    private sealed class ActorCard
    {
        public BattleParticipant Actor;
        public bool IsFriendly;
        public BattleTargetHighlight Highlight;
        public BaseCharacter Character;
        public SpriteRenderer Sprite;
        public RectTransform Root, TimeRoot, TimeFill;
        public RectTransform StaminaRoot, StaminaFill;
        public RectTransform ElementRoot;
        public Text ElementLabel;
        public Image TimeImage;
        public Image StaminaImage;
        public Text TimeLabel;
        public Text StaminaLabel;
        public GameObject FocusFrame;
        public GameObject ActingFrame;
        public int GaugeState = -1, NameState = -1;
        public float LastProgress = -1;
        public BattleActorCardView View;
    }

    public static WorldBattleHud Create(BattleManager owner)
    {
        var go = new GameObject("Battle HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(owner.transform, false);
        var hud = go.AddComponent<WorldBattleHud>();
        hud.Build(owner);
        return hud;
    }

    private void Build(BattleManager owner)
    {
        manager = owner;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;

        controls = Panel(transform, "Controls", new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(680, 214));
        controls.GetComponent<Image>().raycastTarget = false;
        status = Label(controls, "", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(656, 36), 20);
        switchHint = Label(controls, "Clic en un aliado con ATB listo para cambiar", new Vector2(.5f, 1),
            new Vector2(.5f, 1), new Vector2(0, -109), new Vector2(650, 22), 15);
        switchHint.color = new Color(.55f, .85f, .91f);
        switchHint.gameObject.SetActive(false);
        comboPanel = Panel(transform, "Combo del grupo", new Vector2(.5f, 1), new Vector2(.5f, 1),
            new Vector2(0, -12), new Vector2(230, 48));
        comboPanel.GetComponent<Image>().raycastTarget = false;
        comboLabel = Label(comboPanel, "", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -2), new Vector2(220, 25), 17);
        var comboTrack = Panel(comboPanel, "Barra de combo", new Vector2(.5f, 1), new Vector2(.5f, 1),
            new Vector2(0, -31), new Vector2(204, 10));
        comboTrack.GetComponent<Image>().raycastTarget = false;
        var fillObject = new GameObject("Puntos de combo", typeof(RectTransform), typeof(Image));
        comboFill = fillObject.GetComponent<RectTransform>();
        comboFill.SetParent(comboTrack, false);
        comboFill.anchorMin = Vector2.zero;
        comboFill.anchorMax = Vector2.one;
        comboFill.offsetMin = comboFill.offsetMax = Vector2.zero;
        fillObject.GetComponent<Image>().color = new Color(.96f, .66f, .22f);
        fillObject.GetComponent<Image>().raycastTarget = false;
        environmentMarker = Panel(transform, "Objetivo de entorno", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(112, 25));
        environmentMarker.GetComponent<Image>().color = new Color(1f, .79f, .25f);
        environmentMarker.GetComponent<Image>().raycastTarget = false;
        var markerLabel = Label(environmentMarker, "OBJETIVO", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(108, 25), 15);
        markerLabel.color = new Color(.12f, .12f, .1f);
        environmentMarker.gameObject.SetActive(false);
        if (EventSystem.current == null)
        {
            var events = new GameObject("Battle EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            events.transform.SetParent(transform, false);
        }
    }

    public void BuildTimeGauges(IReadOnlyList<BattleParticipant> participants)
    {
        foreach (var card in actorCards)
        {
            card.Highlight?.Dispose();
            if (card.Root != null) Destroy(card.Root.gameObject);
            if (card.TimeRoot != null) Destroy(card.TimeRoot.gameObject);
            if (card.StaminaRoot != null) Destroy(card.StaminaRoot.gameObject);
            if (card.ElementRoot != null) Destroy(card.ElementRoot.gameObject);
        }
        actorCards.Clear();
        if (participants == null) return;
        foreach (var actor in participants)
        {
            var character = manager.CharacterFor(actor);
            if (character == null) continue;
            bool ally = manager.IsFriendly(character);
            var root = Panel(transform, "Combatant " + actor.Data.characterName,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(236, 84));
            var background = root.GetComponent<Image>();
            background.color = Color.clear;
            background.raycastTarget = false;
            var prefab = Resources.Load<GameObject>("UI/BattleActorCard");
            if (prefab == null) { Destroy(root.gameObject); continue; }
            var instance = Instantiate(prefab, root, false);
            var rect = (RectTransform)instance.transform;
            rect.localScale = Vector3.one * .62f;
            // El prefab de UITest tiene espacio vacío bajo el panel visible.
            rect.anchoredPosition = new Vector2(0, -26);
            var view = instance.GetComponent<BattleActorCardView>();
            var focusFrame = CreateFocusFrame(root, "Objetivo", new Color(1f, .8f, .25f, 1f));
            var actingFrame = CreateFocusFrame(root, "Personaje activo", new Color(.3f, .86f, 1f, 1f));
            var timeRoot = Panel(transform, "ATB " + actor.Data.characterName,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(124, 30));
            timeRoot.GetComponent<Image>().color = Color.clear;
            timeRoot.GetComponent<Image>().raycastTarget = false;
            var time = SmallTrack(timeRoot, -3, 6, new Color(.26f, .72f, .84f), out var timeImage);
            var timeLabel = Label(timeRoot, "", new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(0, -10), new Vector2(124, 18), 13);
            timeLabel.gameObject.SetActive(false);
            RectTransform staminaRoot = null, staminaFill = null;
            Image staminaImage = null;
            Text staminaLabel = null;
            if (actor.MaxStamina > 0)
            {
                staminaRoot = Panel(transform, "Aguante " + actor.Data.characterName,
                    new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(124, 24));
                staminaRoot.GetComponent<Image>().color = Color.clear;
                staminaRoot.GetComponent<Image>().raycastTarget = false;
                staminaFill = SmallTrack(staminaRoot, -3, 6, new Color(.95f, .68f, .22f), out staminaImage);
                staminaLabel = Label(staminaRoot, "RUPTURA", new Vector2(.5f, 1), new Vector2(.5f, 1),
                    new Vector2(0, -10), new Vector2(124, 18), 13);
                staminaLabel.gameObject.SetActive(false);
            }
            var elementRoot = Panel(transform, "Elemento " + actor.Data.characterName, new Vector2(.5f, .5f),
                new Vector2(.5f, .5f), Vector2.zero, new Vector2(172, 36));
            elementRoot.GetComponent<Image>().raycastTarget = false;
            var elementLabel = Label(elementRoot, "", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(168, 34), 14);
            elementRoot.gameObject.SetActive(false);
            actorCards.Add(new ActorCard { Actor = actor, IsFriendly = ally, Character = character,
                Sprite = character.GetComponentInChildren<SpriteRenderer>(), Root = root, View = view,
                TimeRoot = timeRoot, TimeFill = time, TimeImage = timeImage, TimeLabel = timeLabel,
                StaminaRoot = staminaRoot, StaminaFill = staminaFill, StaminaImage = staminaImage, StaminaLabel = staminaLabel,
                ElementRoot = elementRoot, ElementLabel = elementLabel, FocusFrame = focusFrame, ActingFrame = actingFrame });
        }
        RefreshTimeGauges();
    }

    private static GameObject CreateFocusFrame(RectTransform parent, string name, Color color)
    {
        var frame = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)frame.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        AddEdge(rect, new Vector2(.5f, 1), new Vector2(0, -1), new Vector2(parent.sizeDelta.x, 2), color);
        AddEdge(rect, new Vector2(.5f, 0), new Vector2(0, 1), new Vector2(parent.sizeDelta.x, 2), color);
        AddEdge(rect, new Vector2(0, .5f), new Vector2(1, 0), new Vector2(2, parent.sizeDelta.y), color);
        AddEdge(rect, new Vector2(1, .5f), new Vector2(-1, 0), new Vector2(2, parent.sizeDelta.y), color);
        frame.SetActive(false);
        return frame;
    }

    private static void AddEdge(RectTransform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        var edge = Panel(parent, "Borde", anchor, new Vector2(.5f, .5f), position, size);
        var image = edge.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static RectTransform SmallTrack(Transform parent, float y, float height, Color color, out Image image)
    {
        var track = Panel(parent, "Track", new Vector2(.5f, 1), new Vector2(.5f, 1),
            new Vector2(0, y), new Vector2(120, height));
        track.GetComponent<Image>().color = new Color(.12f, .18f, .2f);
        track.GetComponent<Image>().raycastTarget = false;
        var fill = Panel(track, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        image = fill.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return fill;
    }

    public void RefreshTimeGauges()
    {
        if (manager == null) return;
        if (comboLabel != null && comboFill != null)
        {
            string value = $"Combo del grupo  {manager.ComboPoints}/{manager.ComboCapacity}";
            if (comboLabel.text != value) comboLabel.text = value;
            comboFill.anchorMax = new Vector2((float)manager.ComboPoints / manager.ComboCapacity, 1);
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
            card.View.SetVitals(actor.CurrentHealth, actor.Data.maxHealth, actor.CurrentMana, actor.Data.maxMana);
            card.View.SetEffects(actor.Statuses);
            float progress = actor.IsDefeated ? 0 : manager.TimeGauge.Progress(actor);
            if (card.LastProgress != progress)
            {
                card.LastProgress = progress;
                card.TimeFill.anchorMax = new Vector2(progress, 1);
            }
            int gaugeState = actor.IsDefeated ? 3 : actor.IsStunned ? 2 : acting ? 4 : ready ? 1 : 0;
            if (card.GaugeState != gaugeState)
            {
                card.GaugeState = gaugeState;
                card.TimeImage.color = gaugeState == 3 ? Color.gray :
                    gaugeState == 2 ? new Color(.65f, .55f, .3f) :
                    gaugeState == 4 ? new Color(.3f, .86f, 1f) :
                    gaugeState == 1 ? new Color(.45f, .9f, 1f) : new Color(.26f, .72f, .84f);
                card.TimeLabel.text = gaugeState == 3 ? "KO" : gaugeState == 2 ? "ATURDIDO" :
                    gaugeState == 4 ? "EN TURNO" : gaugeState == 1 ? "ATB LISTO" : "";
                card.TimeLabel.gameObject.SetActive(gaugeState != 0);
            }
            bool selected = currentPage == Page.Target && manager.IsTargetHighlighted(card.Character);
            if (card.FocusFrame.activeSelf != selected) card.FocusFrame.SetActive(selected);
            if (card.ActingFrame.activeSelf != (acting && !selected)) card.ActingFrame.SetActive(acting && !selected);
            int nameState = (selected || acting ? 1 : 0) | (actor.IsDefeated ? 2 : 0) |
                (actor.IsGuarding && !actor.IsDefeated ? 4 : 0);
            if (card.NameState != nameState)
            {
                card.NameState = nameState;
                card.View.SetName(((nameState & 1) != 0 ? "> " : "") + actor.Data.characterName +
                    ((nameState & 2) != 0 ? " · Derrotado" : (nameState & 4) != 0 ? " · Guardia" : ""));
            }
        }
    }

    // Las tarjetas visibles también sirven como superficie de selección táctil.
    public bool TryPickTargetCard(Vector2 screenPoint, List<BaseCharacter> validTargets, out BaseCharacter target)
    {
        target = null;
        float bestDistance = float.PositiveInfinity;
        foreach (var card in actorCards)
        {
            if (card.Character == null || !validTargets.Contains(card.Character) ||
                card.Root == null || !card.Root.gameObject.activeInHierarchy ||
                !RectTransformUtility.RectangleContainsScreenPoint(card.Root, screenPoint, null)) continue;
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, card.Root.TransformPoint(card.Root.rect.center));
            float distance = (center - screenPoint).sqrMagnitude;
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            target = card.Character;
        }
        return target != null;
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
            parryPanel = Panel(transform, "Parry", new Vector2(.5f, 0), new Vector2(.5f, 0),
                new Vector2(0, 92), new Vector2(340, 44));
            var button = parryPanel.gameObject.AddComponent<Button>();
            button.targetGraphic = parryPanel.GetComponent<Image>();
            button.onClick.AddListener(manager.TryCombatTiming);
            parryLabel = Label(parryPanel, "", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(330, 42), 19);
        }
        parryPanel.gameObject.SetActive(true);
        parryPanel.GetComponent<Image>().color = cue == 2 ? new Color(.12f, .56f, .4f) : new Color(.38f, .23f, .12f);
        parryLabel.text = cue == 2 ? "¡PARRY! · Espacio" : cue == 3 ? "Demasiado pronto" : "Prepárate · Parry";
    }

    public void SetTimedHitCue(bool visible)
    {
        SetParryCue(visible ? 2 : 0);
        if (visible && parryLabel != null) parryLabel.text = "¡Golpe doble! · Espacio";
    }

    public void Show(Page page, string message, BaseCharacter player, BaseCharacter enemy, bool guarding)
    {
        bool reuseTargetButtons = renderedPage == Page.Target && page == Page.Target &&
            renderedTargetCycle == manager.CanCycle;
        if (currentPage != page) listPage = 0;
        currentPage = page;
        controls.sizeDelta = new Vector2(680,
            page == Page.Abilities || page == Page.Items || page == Page.Environment ? 214 :
            page == Page.Waiting || page == Page.Positioning ? 54 : page == Page.Actions ? 138 : 110);
        switchHint.gameObject.SetActive(page == Page.Actions);
        status.text = message;
        BringTargetToFront(page == Page.Target ? enemy : null);
        RefreshTimeGauges();
        // Cambiar el objetivo o recibir un pulso no debe reiniciar el foco del menú.
        if (reuseTargetButtons) return;
        renderedPage = page;
        renderedTargetCycle = page == Page.Target && manager.CanCycle;
        ClearButtons();
        switch (page)
        {
            case Page.Actions:
                if (manager.EnvironmentOptions.Count > 0)
                {
                    ButtonAt("Atacar", -272, -72, manager.SelectAttack, 128);
                    ButtonAt("Habilidades", -136, -72, manager.OpenAbilities, 128);
                    ButtonAt("Objetos", 0, -72, manager.OpenItems, 128);
                    ButtonAt("Defender", 136, -72, manager.Defend, 128);
                    ButtonAt("Entorno", 272, -72, manager.OpenEnvironment, 128);
                }
                else
                {
                    ButtonAt("Atacar", -246, -72, manager.SelectAttack);
                    ButtonAt("Habilidades", -82, -72, manager.OpenAbilities);
                    ButtonAt("Objetos", 82, -72, manager.OpenItems);
                    ButtonAt("Defender", 246, -72, manager.Defend);
                }
                break;
            case Page.Abilities:
            case Page.Items:
            case Page.Environment: BuildList(); break;
            case Page.EnvironmentConfirm:
                ButtonAt("Activar", -82, -72, manager.ConfirmEnvironment);
                ButtonAt("Cancelar", 82, -72, manager.BackToActions);
                break;
            case Page.Target:
                if (manager.CanCycle)
                {
                    ButtonAt("Anterior", -246, -72, () => manager.CycleTarget(-1));
                    ButtonAt("Siguiente", 246, -72, () => manager.CycleTarget(1));
                    ButtonAt("Confirmar", -82, -72, manager.ConfirmAttack);
                    ButtonAt("Cancelar", 82, -72, manager.CancelAttack);
                }
                else
                {
                    ButtonAt("Confirmar", -82, -72, manager.ConfirmAttack);
                    ButtonAt("Cancelar", 82, -72, manager.CancelAttack);
                }
                break;
            case Page.Won: ButtonAt("Continuar", 0, -72, manager.ContinueAfterVictory); break;
            case Page.Lost:
                if (SaveService.HasSave) ButtonAt("Cargar partida", 0, -72, manager.LoadLastSave);
                else
                {
                    status.text = "DERROTA · No hay una partida guardada";
                    ButtonAt("Salir del juego", 0, -72, manager.ExitAfterDefeat);
                }
                break;
        }
        focusPending = true;
    }

    private void BringTargetToFront(BaseCharacter target)
    {
        if (frontTarget == target) return;
        frontTarget = target;
        if (target == null) return;
        foreach (var card in actorCards)
            if (card.Character == target)
            {
                card.Root.SetAsLastSibling();
                controls.SetAsLastSibling();
                if (parryPanel != null) parryPanel.SetAsLastSibling();
                break;
            }
    }

    private void BuildList()
    {
        bool abilities = currentPage == Page.Abilities;
        bool environment = currentPage == Page.Environment;
        var skills = manager.Abilities;
        var items = manager.Items;
        var elements = manager.EnvironmentOptions;
        int count = environment ? elements.Count : abilities ? (skills?.Count ?? 0) : items.Count;
        int pages = Mathf.Max(1, (count + 3) / 4);
        listPage = Mathf.Clamp(listPage, 0, pages - 1);
        if (count == 0) Label(controls, environment ? "Sin elementos disponibles" : abilities ? "Sin habilidades" : "Sin objetos", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -85), new Vector2(400, 36), 18).gameObject.name = "Empty list";
        for (int i = 0; i < 4 && listPage * 4 + i < count; i++)
        {
            int index = listPage * 4 + i;
            float x = i % 2 == 0 ? -164 : 164;
            float y = i < 2 ? -62 : -112;
            if (environment)
            {
                var element = elements[index];
                ButtonAt(element.displayName, x, y, () => manager.SelectEnvironment(element), 310);
            }
            else if (abilities)
            {
                var ability = skills[index];
                if (ability != null)
                    ButtonAt(manager.AbilityButtonLabel(ability), x, y, () => manager.SelectAbility(ability), 310, manager.CanSelectAbility(ability));
            }
            else
            {
                var item = items[index];
                ButtonAt($"{item.displayName} × {manager.ItemCount(item)}", x, y, () => manager.SelectItem(item), 310);
            }
        }
        ButtonAt("Anterior", -164, -166, () => ChangeListPage(-1), 145, listPage > 0);
        ButtonAt("Volver", 0, -166, manager.BackToActions, 145);
        ButtonAt("Siguiente", 164, -166, () => ChangeListPage(1), 145, listPage + 1 < pages);
    }

    private void ChangeListPage(int delta)
    {
        listPage += delta;
        ClearButtons();
        BuildList();
        focusPending = true;
    }

    private void Update()
    {
        if (!focusPending || controls == null || EventSystem.current == null) return;
        focusPending = false;
        var events = EventSystem.current;
        // En objetivos las direcciones cambian el personaje y Enter confirma.
        // Los botones siguen disponibles para el ratón.
        if (currentPage == Page.Target)
        {
            events.SetSelectedGameObject(null);
            return;
        }
        foreach (var button in controls.GetComponentsInChildren<Button>())
        {
            if (!button.isActiveAndEnabled || !button.IsInteractable()) continue;
            events.SetSelectedGameObject(button.gameObject);
            return;
        }
        events.SetSelectedGameObject(null);
    }

    private void ClearButtons()
    {
        for (int i = controls.childCount - 1; i >= 0; i--)
        {
            var child = controls.GetChild(i);
            if (child == status.transform || child == switchHint.transform) continue;
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
            child.SetParent(null);
        }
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
            bool show = !hideCombatantUI && manager != null && manager.IsTargetHighlighted(card.Character);
            if (show && card.Highlight == null) card.Highlight = new BattleTargetHighlight(manager.transform);
            card.Highlight?.Update(card.Sprite, card.Character, show);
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
        ReservePanel(canvasRect, controls);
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
            bool visible = label.Length > 0 && !actor.IsDefeated && card.Character != null && card.Character.gameObject.activeInHierarchy &&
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
                card.Root.gameObject.SetActive(false);
                card.TimeRoot.gameObject.SetActive(false);
                if (!manager.ShowEnemyStamina || card.StaminaRoot == null || card.Actor.IsDefeated) continue;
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
                    Vector2 p = ClampToScreen(new Vector2(actor.Bounds.center.x, actor.Bounds.yMin - 16), card.StaminaRoot.sizeDelta, screen);
                    card.StaminaRoot.anchoredPosition = p;
                    SetVisible(card.StaminaRoot, true);
                    occupiedCards.Add(new Rect(p - card.StaminaRoot.sizeDelta * .5f, card.StaminaRoot.sizeDelta));
                }
                else SetVisible(card.StaminaRoot, false);
                continue;
            }
            Vector2 size = card.TimeRoot.sizeDelta;
            Vector2 preferred = new Vector2(actor.Bounds.center.x, actor.Bounds.yMin - 4 - size.y * .5f);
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
                Vector2 staminaPosition = position + new Vector2(0, -staminaOffset);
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
        // La tarjeta del objetivo actual conserva su tamaño y obtiene espacio primero.
        for (int pass = 0; pass < 2; pass++)
        foreach (var actor in projectedActors)
        {
            var card = actor.Card;
            if (!card.IsFriendly && !manager.ShowEnemyCombatantUI) continue;
            bool focused = frontTarget != null && card.Character == frontTarget;
            if (focused != (pass == 0)) continue;
            Vector2 size = card.Root.sizeDelta;
            Vector2 position = FindCardPosition(actor.Bounds, size, screen, focused, out float scale);
            card.Root.localScale = Vector3.one * scale;
            card.Root.anchoredPosition = position;
            card.Root.gameObject.SetActive(true);
            Vector2 displayedSize = size * scale;
            occupiedCards.Add(new Rect(position - displayedSize * .5f, displayedSize));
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
        card.Root.gameObject.SetActive(visible);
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

    private Vector2 FindCardPosition(Rect actorBounds, Vector2 size, Rect screen, bool focused, out float bestScale)
    {
        Vector2 best = Vector2.zero;
        bestScale = 1;
        float bestCost = float.PositiveInfinity;
        // La posición sobre su dueño tiene prioridad. Solo se permiten ajustes pequeños
        // y una reducción temporal cuando las tarjetas se pisan.
        for (int scaleStep = 0; scaleStep <= (focused ? 0 : 3); scaleStep++)
        {
            float scale = 1 - scaleStep * .1f;
            Vector2 displayedSize = size * scale;
            Vector2 preferred = new Vector2(actorBounds.center.x, actorBounds.yMax + 5 + displayedSize.y * .5f);
            const float horizontalStep = 12;
            const float verticalStep = 12;
            const int horizontalSteps = 3;
            const int verticalSteps = 2;
            for (int row = 0; row <= verticalSteps; row++)
            for (int column = -horizontalSteps; column <= horizontalSteps; column++)
            {
                Vector2 point = preferred + new Vector2(column * horizontalStep, row * verticalStep);
                point = ClampToScreen(point, displayedSize, screen);
                var rect = new Rect(point - displayedSize * .5f, displayedSize);
                float overlap = 0;
                foreach (var used in occupiedCards)
                {
                    float width = Mathf.Max(0, Mathf.Min(rect.xMax + 3, used.xMax) - Mathf.Max(rect.xMin - 3, used.xMin));
                    float height = Mathf.Max(0, Mathf.Min(rect.yMax + 3, used.yMax) - Mathf.Max(rect.yMin - 3, used.yMin));
                    overlap += width * height;
                }
                Vector2 displacement = point - preferred;
                float shrink = 1 - scale;
                float cost = overlap * 2 + 2 * displacement.x * displacement.x +
                    2.5f * displacement.y * displacement.y + 18000 * shrink * shrink;
                if (cost < bestCost) { bestCost = cost; best = point; bestScale = scale; }
            }
        }
        return best;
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
            Vector2 point = ClampToScreen(candidate, size, screen);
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


    private static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(.07f, .12f, .15f, .96f);
        return rect;
    }

    private Text Label(Transform parent, string value, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        var label = go.GetComponent<Text>();
        label.font = font;
        label.fontSize = fontSize;
        label.color = new Color(.95f, .85f, .65f);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    private static RectTransform Bar(Transform parent, Color color)
    {
        var track = Panel(parent, "Health track", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -43), new Vector2(316, 18));
        var go = new GameObject("Health", typeof(RectTransform), typeof(Image));
        var fill = go.GetComponent<RectTransform>();
        fill.SetParent(track, false);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(2, 2);
        fill.offsetMax = new Vector2(-2, -2);
        go.GetComponent<Image>().color = color;
        return fill;
    }

    private static void SetFill(RectTransform fill, float current, float max)
    {
        fill.anchorMax = new Vector2(max > 0 ? Mathf.Clamp01(current / max) : 0, 1);
    }

    private void ButtonAt(string title, float x, float y, Action action, float width = 156, bool enabled = true)
    {
        var rect = Panel(controls, "Action", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(x, y), new Vector2(width, 42));
        var image = rect.GetComponent<Image>();
        image.color = Color.white;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.interactable = enabled;
        var colors = button.colors;
        colors.normalColor = new Color(.16f, .28f, .31f);
        colors.highlightedColor = new Color(.27f, .45f, .48f);
        colors.selectedColor = new Color(.32f, .52f, .53f);
        colors.pressedColor = new Color(.22f, .39f, .41f);
        colors.disabledColor = new Color(.13f, .18f, .19f);
        button.colors = colors;
        if (currentPage == Page.Target) button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => action());
        Label(rect, title, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(width - 8, 40), 17);
    }
}
