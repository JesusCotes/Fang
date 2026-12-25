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
