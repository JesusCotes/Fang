using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WorldBattleHud : MonoBehaviour
{
    public enum Page { Positioning, Actions, Abilities, Items, Target, Waiting, Won, Lost }

    private BattleManager manager;
    private Font font;
    private Text status, playerName, enemyName;
    private RectTransform playerFill, enemyFill, targetMarker, controls;
    private BaseCharacter targetCharacter;
    private Page currentPage;
    private int listPage;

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

        var p = Panel(transform, "Player", new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(340, 76));
        var e = Panel(transform, "Enemy", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(340, 76));
        playerName = Label(p, "", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(326, 30), 19);
        enemyName = Label(e, "", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(326, 30), 19);
        playerFill = Bar(p, new Color(.24f, .74f, .58f));
        enemyFill = Bar(e, new Color(.85f, .38f, .3f));
        controls = Panel(transform, "Controls", new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(680, 214));
        status = Label(controls, "", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(656, 36), 20);
        targetMarker = Panel(transform, "Target marker", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(130, 30));
        targetMarker.GetComponent<Image>().color = new Color(.94f, .75f, .38f);
        targetMarker.GetComponent<Image>().raycastTarget = false;
        var markerText = Label(targetMarker, "OBJETIVO", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(126, 28), 15);
        markerText.color = new Color(.08f, .14f, .17f);
        targetMarker.gameObject.SetActive(false);
        if (EventSystem.current == null)
        {
            var events = new GameObject("Battle EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            events.transform.SetParent(transform, false);
        }
    }

    public void Show(Page page, string message, BaseCharacter player, BaseCharacter enemy, bool guarding)
    {
        if (currentPage != page) listPage = 0;
        currentPage = page;
        controls.sizeDelta = new Vector2(680,
            page == Page.Abilities || page == Page.Items ? 214 :
            page == Page.Waiting || page == Page.Positioning ? 54 : 110);
        status.text = message;
        if (player != null && player.characterData != null)
        {
            playerName.text = $"{player.characterData.characterName}  {player.currentHealth:0.##}/{player.characterData.maxHealth:0.##} HP  ·  {player.currentMana:0.##} MP" + (guarding ? " · Guardia" : "") + (manager.PlayerPoisonTurns > 0 ? $" · Veneno {manager.PlayerPoisonTurns}" : "");
            SetFill(playerFill, player.currentHealth, player.characterData.maxHealth);
        }
        if (enemy != null && enemy.characterData != null)
        {
            enemyName.text = $"{enemy.characterData.characterName}  {enemy.currentHealth:0.##}/{enemy.characterData.maxHealth:0.##} HP";
            SetFill(enemyFill, enemy.currentHealth, enemy.characterData.maxHealth);
        }
        targetCharacter = enemy;
        targetMarker.gameObject.SetActive(page == Page.Target);
        ClearButtons();
        switch (page)
        {
            case Page.Actions:
                ButtonAt("Atacar", -246, -72, manager.SelectAttack);
                ButtonAt("Habilidades", -82, -72, manager.OpenAbilities);
                ButtonAt("Objetos", 82, -72, manager.OpenItems);
                ButtonAt("Defender", 246, -72, manager.Defend);
                break;
            case Page.Abilities:
            case Page.Items: BuildList(); break;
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
            case Page.Lost: ButtonAt("Reintentar", 0, -72, manager.RetryBattle); break;
        }
    }

    private void BuildList()
    {
        bool abilities = currentPage == Page.Abilities;
        var skills = manager.Abilities;
        var items = manager.Items;
        int count = abilities ? (skills?.Count ?? 0) : items.Count;
        int pages = Mathf.Max(1, (count + 3) / 4);
        listPage = Mathf.Clamp(listPage, 0, pages - 1);
        if (count == 0) Label(controls, abilities ? "Sin habilidades" : "Sin objetos", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -85), new Vector2(400, 36), 18).gameObject.name = "Empty list";
        for (int i = 0; i < 4 && listPage * 4 + i < count; i++)
        {
            int index = listPage * 4 + i;
            float x = i % 2 == 0 ? -164 : 164;
            float y = i < 2 ? -62 : -112;
            if (abilities)
            {
                var ability = skills[index];
                if (ability != null)
                    ButtonAt($"{ability.displayName} · {ability.manaCost} MP", x, y, () => manager.SelectAbility(ability), 310, ability.manaCost <= manager.PlayerMana);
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
    }

    private void ClearButtons()
    {
        for (int i = controls.childCount - 1; i >= 0; i--)
        {
            var child = controls.GetChild(i);
            if (child == status.transform) continue;
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
            child.SetParent(null);
        }
    }

    private void LateUpdate()
    {
        if (currentPage != Page.Target || targetCharacter == null || Camera.main == null) return;
        var sprite = targetCharacter.GetComponentInChildren<SpriteRenderer>();
        Vector3 point = sprite != null ? new Vector3(sprite.bounds.center.x, sprite.bounds.max.y + .25f, 0f)
            : targetCharacter.transform.position + Vector3.up * 2f;
        Vector3 screen = Camera.main.WorldToScreenPoint(point);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, null, out Vector2 local))
            targetMarker.anchoredPosition = local;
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
        image.color = new Color(.16f, .28f, .31f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.interactable = enabled;
        button.onClick.AddListener(() => action());
        Label(rect, title, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(width - 8, 40), 17);
    }
}
