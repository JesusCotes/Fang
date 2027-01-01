using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FangConversationPanel : MonoBehaviour
{
    public Image portrait;
    public TMP_Text initial, speaker, line;
    public ScrollRect body, choices;
    public Button next, option;
    public TMP_Text hint;
    [Min(1)] public int visibleChoices = 4;
    [Min(36)] public float maxTextHeight = 164;
    [Min(0)] public float gap = 3;
    [Min(0)] public float charactersPerSecond = 45;
    private int total;
    private float started;

    public void Reveal()
    {
        if (charactersPerSecond <= 0) return;
        line.ForceMeshUpdate();
        total = line.textInfo.characterCount;
        started = Time.unscaledTime;
        line.maxVisibleCharacters = 1;
    }

    private void Update()
    {
        if (total <= 0) return;
        int visible = 1 + Mathf.FloorToInt((Time.unscaledTime - started) * charactersPerSecond);
        if (visible >= total || charactersPerSecond <= 0) Complete();
        else line.maxVisibleCharacters = visible;
    }

    public bool Complete()
    {
        if (total <= 0) return false;
        total = 0;
        line.maxVisibleCharacters = int.MaxValue;
        return true;
    }
}
