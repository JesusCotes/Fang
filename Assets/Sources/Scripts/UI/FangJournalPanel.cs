using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FangJournalPanel : MonoBehaviour
{
    public RectTransform window, detail;
    public Button quests, items, close, load, confirm, cancel, entry, track;
    public ScrollRect list, body;
    public TMP_Text empty, footer, title, subtitle, description, objectives, objective;
    public Image icon;
    [Min(1)] public int columns = 1;
    public Vector2 spacing = new Vector2(8, 6);
    [Min(0)] public float safeMargin = 20;
}
