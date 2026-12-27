using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Vista reutilizable del diseño de UITest. No controla la lógica de combate.
public class BattleActorCardView : MonoBehaviour
{
    [SerializeField] private TMP_Text characterName;
    [SerializeField] private TMP_Text healthText, manaText;
    [SerializeField] private Slider healthBar, manaBar;
    [SerializeField] private GameObject[] statusIcons;
    private float lastHealth = float.NaN, lastMaxHealth = float.NaN;
    private float lastMana = float.NaN, lastMaxMana = float.NaN;
    private int lastEffects = -1;
    private string lastName;

    public void SetName(string value)
    {
        if (lastName == value) return;
        lastName = value;
        characterName.text = value;
    }

    public void SetVitals(float health, float maxHealth, float mana, float maxMana)
    {
        if (health != lastHealth || maxHealth != lastMaxHealth)
        {
            lastHealth = health;
            lastMaxHealth = maxHealth;
            healthText.text = $"{health:0}/{maxHealth:0}";
            healthBar.SetValueWithoutNotify(maxHealth > 0 ? Mathf.Clamp01(health / maxHealth) : 0);
        }
        if (mana != lastMana || maxMana != lastMaxMana)
        {
            lastMana = mana;
            lastMaxMana = maxMana;
            manaText.text = $"{mana:0}/{maxMana:0}";
            manaBar.SetValueWithoutNotify(maxMana > 0 ? Mathf.Clamp01(mana / maxMana) : 0);
        }
    }

    // Los índices corresponden al orden de iconos del prefab y pueden ajustarse en el Inspector.
    public void SetEffects(System.Collections.Generic.IReadOnlyList<BattleStatus> effects)
    {
        if (statusIcons == null) return;
        int mask = 0;
        if (effects != null)
            foreach (var effect in effects)
            {
                int index = effect.Effect == BattleEffect.Poison ? 0 :
                    effect.Effect == BattleEffect.Regeneration ? 1 :
                    effect.Effect == BattleEffect.Stun ? 2 :
                    effect.Effect == BattleEffect.Slow ? 3 :
                    effect.Effect == BattleEffect.Haste ? 4 : -1;
                if (index >= 0 && index < statusIcons.Length && index < 31) mask |= 1 << index;
            }
        if (mask == lastEffects) return;
        for (int i = 0; i < statusIcons.Length; i++) SetStatus(i, i < 31 && (mask & (1 << i)) != 0);
        lastEffects = mask;
    }
    public void SetStatus(int index, bool visible)
    {
        if (statusIcons != null && index >= 0 && index < statusIcons.Length && statusIcons[index] != null)
        {
            statusIcons[index].SetActive(visible);
            lastEffects = -1;
        }
    }
}
