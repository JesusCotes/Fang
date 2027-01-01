using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Grupo e inspección en los bordes de la pantalla. El ATB del mundo sigue bajo los pies.
[System.Serializable]
public sealed class FangBattleGroupView
{
    [SerializeField] private FangPartyRow template;
    [SerializeField] private float rowSpacing = 60;
    private Vector2 initialSize;
    public void Bind(BattleManager owner)
    {
        manager = owner;
        group.gameObject.AddComponent<FangUiAccess>();
        target.gameObject.AddComponent<FangUiAccess>();
        if (FangUiSizing.Scale < 1) group.localScale = target.localScale = Vector3.one * 1.22f;
        initialSize = group.sizeDelta;
        template.gameObject.SetActive(false);
        target.gameObject.SetActive(false);
    }
    private BattleManager manager;
    [SerializeField] private RectTransform group, target;
    private readonly List<FangPartyRow> rows = new List<FangPartyRow>();
    [SerializeField] private TextMeshProUGUI targetCaption, targetName, targetDetails;
    [SerializeField] private RectTransform targetHp;
    private BattleParticipant lastTarget;
    private int lastTargetHealth = -1;

    public static void SetHeader(TextMeshProUGUI label, string text, float width)
    {
        if (label.text == text) return;
        label.text = text;
        ((RectTransform)label.transform).sizeDelta = new Vector2(text.Length * 12 + 12, 20);
        var rule = label.transform.parent.Find("Línea") as RectTransform;
        if (rule == null) return;
        float start = 14 + text.Length * 11 + 14;
        rule.anchoredPosition = new Vector2(start, -15);
        rule.sizeDelta = new Vector2(Mathf.Max(10, width + 14 - start), 2);
    }

    private static void Fill(RectTransform rect, float value, float max)
    {
        var anchor = new Vector2(max > 0 ? Mathf.Clamp01(value / max) : 0, 1);
        if (rect.anchorMax != anchor) rect.anchorMax = anchor;
    }

    public void Rebuild(IReadOnlyList<BattleParticipant> participants)
    {
        foreach (var row in rows) Object.Destroy(row.Root.gameObject);
        rows.Clear();
        if (participants != null)
        foreach (var actor in participants)
        {
            var character = manager.CharacterFor(actor);
            if (character == null || !manager.IsFriendly(character)) continue;
            var row = Object.Instantiate(template, group, false);
            row.Actor = actor;
            row.Prepare(rows.Count);
            row.Character = character;
            row.Root.anchoredPosition += Vector2.down * (rows.Count * rowSpacing);
            row.Name.text = actor.Data.characterName;
            string icon = FangHudIcon.ForCharacter(actor.Data.characterName);
            if (icon == "moon") FangHudIcon.Set(row.Icon, icon, new Color32(180,181,237,255));
            row.Status.rectTransform.anchoredPosition = new Vector2(44 + row.Name.preferredWidth, -13);
            row.Button.onClick.AddListener(() => manager.TrySwitchCommandActor(character));
            row.gameObject.SetActive(true);
            rows.Add(row);
        }
        group.sizeDelta = initialSize + Vector2.up * (Mathf.Max(0, rows.Count - 1) * rowSpacing);
    }

    public void Update(WorldBattleHud.Page page, BaseCharacter enemy)
    {
        bool busy = manager.state == BattleState.Busy;
        group.gameObject.SetActive(!busy && page != WorldBattleHud.Page.Target &&
            page != WorldBattleHud.Page.Won && page != WorldBattleHud.Page.Lost && rows.Count > 0);
        foreach (var row in rows)
        {
            var actor = row.Actor;
            bool active = manager.CommandingCharacter == row.Character && manager.state == BattleState.PlayerTurn;
            bool ready = !actor.IsDefeated && manager.TimeGauge.IsReady(actor);
            float progress = actor.IsDefeated ? 0 : manager.TimeGauge.Progress(actor);
            bool slowed = !actor.IsDefeated && !actor.IsStunned && actor.HasStatus(BattleEffect.Slow);
            row.SetSlowed(slowed);
            string tag = actor.IsDefeated ? "DERROTADO" : active ? "ACTIVO" : ready ? "LISTO" :
                slowed ? "LENTITUD" : "CARGANDO";
            if (row.Tag.text != tag) row.Tag.text = tag;
            int hp = Mathf.CeilToInt(actor.CurrentHealth), mp = Mathf.CeilToInt(actor.CurrentMana);
            if (hp != row.LastHp) { row.LastHp = hp; row.HpText.text = $"HP {hp}/{actor.Data.maxHealth:0}"; }
            if (mp != row.LastMp) { row.LastMp = mp; row.MpText.text = $"MP {mp}/{actor.Data.maxMana:0}"; }
            int percent = Mathf.FloorToInt(progress * 100);
            if (percent != row.LastPercent)
            {
                row.LastPercent = percent;
                row.AtbText.text = ready ? "LISTO" : percent + "%";
            }
            row.ResourcesChanged(new Vector2(
                actor.Data.maxHealth > 0 ? Mathf.Clamp01((float)actor.CurrentHealth / actor.Data.maxHealth) : 0,
                actor.Data.maxMana > 0 ? Mathf.Clamp01((float)actor.CurrentMana / actor.Data.maxMana) : 0));
            Fill(row.Atb, progress, 1);
            row.Marker.enabled = active;
            row.Name.color = active ? new Color32(255, 225, 161, 255) : FangUiCanvas.Theme.title;
            bool hasStatus = false;
            foreach (var status in actor.Statuses) if (status.Remaining > 0) { hasStatus = true; break; }
            row.Status.enabled = hasStatus;
            row.Button.interactable = ready && page == WorldBattleHud.Page.Actions;
        }
    }

    public void SetTarget(BattleParticipant actor, bool visible, bool selecting)
    {
        target.gameObject.SetActive(visible && actor != null);
        if (!visible || actor == null) return;
        SetHeader(targetCaption, selecting ? "OBJETIVO" : "INSPECCIÓN", 222);
        if (lastTarget != actor) { lastTarget = actor; lastTargetHealth = -1; }
        string name = actor.Data.characterName;
        if (!manager.IsFriendly(manager.CharacterFor(actor)) && name.IndexOf("enemigo", System.StringComparison.OrdinalIgnoreCase) < 0)
            name += " enemigo";
        if (targetName.text != name) targetName.text = name;
        int hp = Mathf.CeilToInt(actor.CurrentHealth);
        string effect = actor.IsDefeated ? "Derrotado" : actor.IsGuarding ? "Guardia" : "Sin estados";
        foreach (var status in actor.Statuses)
            if (status.Remaining > 0 && !string.IsNullOrEmpty(BattleStatusRules.Name(status.Effect)))
                effect = BattleStatusRules.Name(status.Effect);
        bool friendly = manager.IsFriendly(manager.CharacterFor(actor));
        targetHp.GetComponent<Image>().color = friendly ? FangUiCanvas.Theme.health : new Color32(213, 138, 117, 255);
        string detail = friendly
            ? $"HP {hp}/{actor.Data.maxHealth:0} · MP {Mathf.CeilToInt(actor.CurrentMana)}/{actor.Data.maxMana:0} · {effect}"
            : $"Salud estimada · {Mathf.RoundToInt(actor.CurrentHealth / Mathf.Max(1, actor.Data.maxHealth) * 100)}% · {effect}";
        if (hp != lastTargetHealth || targetDetails.text != detail) { lastTargetHealth = hp; targetDetails.text = detail; }
        Fill(targetHp, actor.CurrentHealth, actor.Data.maxHealth);
    }
}
