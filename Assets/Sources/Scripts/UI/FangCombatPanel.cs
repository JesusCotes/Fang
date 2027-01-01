using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Referencias de cada vista. Los nombres de los hijos se pueden cambiar libremente.
public sealed class FangCombatPanel : MonoBehaviour
{
    public TextMeshProUGUI title, empty;
    public Image fill;
    public Button[] buttons;
    public Color ready = new Color(.12f,.56f,.4f,.82f);
    public RectTransform Rect => (RectTransform)transform;

    private float fullHeight;
    private Vector2[] navigation;

    // Conserva la geometría editada en el prefab al cambiar de página.
    public void FitRows(int count)
    {
        if (navigation == null)
        {
            fullHeight = Rect.sizeDelta.y;
            navigation = new Vector2[3];
            for (int i = 0; i < 3; i++)
                navigation[i] = ((RectTransform)buttons[i + 4].transform).anchoredPosition;
        }
        var last = (RectTransform)buttons[3].transform;
        var shown = (RectTransform)buttons[Mathf.Clamp(count, 1, 4) - 1].transform;
        float trim = shown.anchoredPosition.y - last.anchoredPosition.y + last.rect.height - shown.rect.height;
        Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, fullHeight - trim);
        for (int i = 0; i < 3; i++)
            ((RectTransform)buttons[i + 4].transform).anchoredPosition = navigation[i] + Vector2.up * trim;
    }
}
