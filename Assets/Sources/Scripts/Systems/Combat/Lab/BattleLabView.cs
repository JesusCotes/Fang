using UnityEngine;
using UnityEngine.UI;

// Vista de pruebas independiente de los personajes de exploración.
public class BattleLabView : MonoBehaviour
{
    public CharacterData playerData;
    public CharacterData enemyData;
    public Text playerName;
    public Text enemyName;
    public Text playerHealthText;
    public Text enemyHealthText;
    public Image playerHealthFill;
    public Image enemyHealthFill;
    private GameObject timeCanvas;
    private RectTransform playerTime, enemyTime;

    public void BuildTimeGauges()
    {
        if (timeCanvas != null) { timeCanvas.SetActive(true); return; }
        timeCanvas = new GameObject("Lab ATB", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = timeCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = timeCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        playerTime = TimeBar(timeCanvas.transform, playerData.characterName, true, new Color(.24f, .74f, .58f));
        enemyTime = TimeBar(timeCanvas.transform, enemyData.characterName, false, new Color(.85f, .38f, .3f));
    }

    public void RefreshTimeGauges(BattleTimeGauge gauge, BattleParticipant player, BattleParticipant enemy)
    {
        SetTime(playerTime, gauge.Progress(player));
        SetTime(enemyTime, gauge.Progress(enemy));
    }

    public void HideTimeGauges()
    {
        if (timeCanvas != null) timeCanvas.SetActive(false);
    }

    private void OnDestroy()
    {
        if (timeCanvas != null) Destroy(timeCanvas);
    }

    private static void SetTime(RectTransform fill, float progress)
    {
        if (fill != null) fill.anchorMax = new Vector2(progress, 1);
    }

    private static RectTransform TimeBar(Transform parent, string name, bool left, Color color)
    {
        var trackObject = new GameObject(name + " ATB", typeof(RectTransform), typeof(Image));
        var track = trackObject.GetComponent<RectTransform>();
        track.SetParent(parent, false);
        track.anchorMin = track.anchorMax = track.pivot = new Vector2(left ? 0 : 1, 1);
        track.anchoredPosition = new Vector2(left ? 28 : -28, -104);
        track.sizeDelta = new Vector2(300, 24);
        var background = trackObject.GetComponent<Image>();
        background.color = new Color(.07f, .12f, .15f, .96f);
        background.raycastTarget = false;
        var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        var fill = fillObject.GetComponent<RectTransform>();
        fill.SetParent(track, false);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0, 1);
        fill.offsetMin = new Vector2(2, 2);
        fill.offsetMax = new Vector2(-2, -2);
        var image = fillObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        var rect = labelObject.GetComponent<RectTransform>();
        rect.SetParent(track, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 14;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = name + " · ATB";
        return fill;
    }

    private void Start() => ResetDisplay();

    public void ResetDisplay()
    {
        ShowHealth(playerData, playerData != null ? playerData.maxHealth : 0f,
            playerName, playerHealthText, playerHealthFill);
        ShowHealth(enemyData, enemyData != null ? enemyData.maxHealth : 0f,
            enemyName, enemyHealthText, enemyHealthFill);
    }

    public void ShowParticipants(BattleParticipant player, BattleParticipant enemy)
    {
        ShowHealth(player.Data, player.CurrentHealth, playerName, playerHealthText, playerHealthFill);
        ShowHealth(enemy.Data, enemy.CurrentHealth, enemyName, enemyHealthText, enemyHealthFill);
        if (playerName != null && player.IsGuarding) playerName.text += " · Guardia";
        if (enemyName != null && enemy.IsGuarding) enemyName.text += " · Guardia";
    }

    private static void ShowHealth(CharacterData data, float health, Text nameLabel,
        Text healthLabel, Image fill)
    {
        float maximum = data != null ? Mathf.Max(0f, data.maxHealth) : 0f;
        float current = Mathf.Clamp(health, 0f, maximum);
        if (nameLabel != null) nameLabel.text = data != null ? data.characterName : "Sin personaje";
        if (healthLabel != null) healthLabel.text = $"{current:0.##} / {maximum:0.##} HP";
        if (fill != null) fill.fillAmount = maximum > 0f ? current / maximum : 0f;
    }
}
