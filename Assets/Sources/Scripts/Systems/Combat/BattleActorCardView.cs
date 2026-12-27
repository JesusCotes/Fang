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

    public void SetName(string value) => characterName.text = value;

    public void SetVitals(float health, float maxHealth, float mana, float maxMana)
    {
        healthText.text = $"{health:0}/{maxHealth:0}";
        manaText.text = $"{mana:0}/{maxMana:0}";
        healthBar.SetValueWithoutNotify(maxHealth > 0 ? Mathf.Clamp01(health / maxHealth) : 0);
        manaBar.SetValueWithoutNotify(maxMana > 0 ? Mathf.Clamp01(mana / maxMana) : 0);
    }

    // Los índices corresponden al orden de iconos del prefab y pueden ajustarse en el Inspector.
    public void SetEffects(System.Collections.Generic.IReadOnlyList<BattleStatus> effects)
    {
        bool[] visible = new bool[statusIcons.Length];
        if (effects != null)
            foreach (var effect in effects)
            {
                int index = effect.Effect == BattleEffect.Poison ? 0 :
                    effect.Effect == BattleEffect.Regeneration ? 1 :
                    effect.Effect == BattleEffect.Stun ? 2 :
                    effect.Effect == BattleEffect.Slow ? 3 :
                    effect.Effect == BattleEffect.Haste ? 4 : -1;
                if (index >= 0 && index < visible.Length) visible[index] = true;
            }
        for (int i = 0; i < visible.Length; i++) SetStatus(i, visible[i]);
    }
    public void SetStatus(int index, bool visible)
    {
        if (index >= 0 && index < statusIcons.Length && statusIcons[index] != null)
            statusIcons[index].SetActive(visible);
    }
}