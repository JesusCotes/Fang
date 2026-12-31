using System;
using Ink.Runtime;
using Ink.UnityIntegration;
using UnityEngine;

// Presentación de conversaciones Ink.
public class DialogueRunner : MonoBehaviour
{
    private static DialogueRunner instance;
    public static int ClosedFrame { get; private set; } = -1;
    private Story story;
    private RecruitableCharacter recruitment;
    private bool recruitmentPrompt;
    private string speaker;
    private string line;
    private int openedFrame;
    private bool active;
    private Vector2 lineScroll, choiceScroll;

    public static void Open(InkFile file, string speakerName, RecruitableCharacter recruitable = null)
    {
        if (file == null || !file.isCompiled || GameManager.Instance == null || SaveService.IsLoading ||
            GameManager.Instance.currentState != GameState.Exploration ||
            (SceneManagement.Instance != null && SceneManagement.Instance.IsTransitioning)) return;
        if (instance == null) instance = new GameObject("DialogueRunner").AddComponent<DialogueRunner>();
        instance.Begin(file, speakerName, recruitable);
    }

    public static void OpenRecruitment(RecruitableCharacter recruitable)
    {
        if (recruitable == null || GameManager.Instance == null || SaveService.IsLoading ||
            GameManager.Instance.currentState != GameState.Exploration ||
            (SceneManagement.Instance != null && SceneManagement.Instance.IsTransitioning)) return;
        if (instance == null) instance = new GameObject("DialogueRunner").AddComponent<DialogueRunner>();
        if (instance.active) return;
        instance.recruitment = recruitable;
        instance.recruitmentPrompt = true;
        instance.speaker = recruitable.DisplayName;
        instance.active = true;
        instance.openedFrame = Time.frameCount;
        GameManager.Instance.ChangeState(GameState.Dialogue);
    }

    private void Begin(InkFile file, string speakerName, RecruitableCharacter recruitable)
    {
        if (active) return;
        try
        {
            story = new Story(file.storyJson);
            story.BindExternalFunction<string>("has_flag", id => NarrativeProgress.HasFlag(id), true);
            story.BindExternalFunction<string>("quest_state", id => (int)NarrativeProgress.GetQuest(id), true);
            story.BindExternalFunction("can_recruit", () => recruitment != null && recruitment.RecruitmentIssue() == null, true);
            speaker = speakerName;
            recruitment = recruitable;
            recruitmentPrompt = false;
            active = true;
            openedFrame = Time.frameCount;
            GameManager.Instance.ChangeState(GameState.Dialogue);
            Advance();
        }
        catch (Exception e) { Debug.LogException(e); Close(); }
    }

    private void Advance()
    {
        lineScroll = choiceScroll = Vector2.zero;
        try
        {
            while (story.canContinue)
            {
                string next = story.Continue().Trim();
                foreach (string tag in story.currentTags) ApplyTag(tag.Trim());
                if (!string.IsNullOrEmpty(next)) { line = next; return; }
            }
            if (story.currentChoices.Count == 0) Close();
        }
        catch (Exception e) { Debug.LogException(e); Close(); }
    }

    private void ApplyTag(string tag)
    {
        string[] parts = tag.Split(':');
        if (parts.Length == 2 && parts[0] == "flag") NarrativeProgress.SetFlag(parts[1].Trim());
        if (parts.Length == 3 && parts[0] == "quest")
        {
            if (parts[1] == "start") NarrativeProgress.StartQuest(parts[2].Trim());
            if (parts[1] == "complete") NarrativeProgress.CompleteQuest(parts[2].Trim());
        }
        if (parts.Length == 2 && parts[0] == "talk")
            QuestJournal.Report(QuestObjectiveType.Talk, parts[1].Trim());
        if (tag == "recruit" && recruitment != null) recruitment.Recruit();
    }

    private void Choose(int index)
    {
        if (!active || story == null || index < 0 || index >= story.currentChoices.Count) return;
        story.ChooseChoiceIndex(index);
        Advance();
    }

    private void Update()
    {
        if (!active || Time.frameCount == openedFrame) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        if (recruitmentPrompt)
        {
            if (recruitment == null) { Close(); return; }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E)) ConfirmRecruitment();
            return;
        }
        int count = story.currentChoices.Count;
        if (count > 0)
        {
            for (int i = 0; i < Mathf.Min(count, 9); i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { Choose(i); return; }
        }
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            Advance();
    }

    private void Close()
    {
        active = false;
        story = null;
        recruitment = null;
        recruitmentPrompt = false;
        ClosedFrame = Time.frameCount;
        if (GameManager.Instance != null && GameManager.Instance.currentState == GameState.Dialogue)
            GameManager.Instance.ChangeState(GameState.Exploration);
    }

    private void ConfirmRecruitment()
    {
        if (recruitment != null) recruitment.Recruit();
        Close();
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        Close();
        instance = null;
    }

    private void OnGUI()
    {
        if (!active || (!recruitmentPrompt && story == null)) return;
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        if (scale <= 0) return;
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float w = Screen.width / scale, h = Screen.height / scale;
        if (recruitmentPrompt)
        {
            float promptWidth = Mathf.Min(640, w - 48), promptX = (w - promptWidth) * .5f, promptY = (h - 180) * .5f;
            RpgGuiTheme.Panel(new Rect(promptX, promptY, promptWidth, 180));
            GUI.Label(new Rect(promptX + 20, promptY + 12, promptWidth - 40, 38), speaker, RpgGuiTheme.Title);
            string issue = recruitment != null ? recruitment.RecruitmentIssue() : "Aliado no disponible.";
            GUI.Label(new Rect(promptX + 20, promptY + 55, promptWidth - 40, 48),
                issue ?? "¿Quieres incorporar a este personaje al grupo?", RpgGuiTheme.Body);
            if (issue == null && GUI.Button(new Rect(promptX + 20, promptY + 120, 180, 38), "Unir al grupo", RpgGuiTheme.Selected))
                ConfirmRecruitment();
            if (GUI.Button(new Rect(promptX + promptWidth - 200, promptY + 120, 180, 38), "Cancelar", RpgGuiTheme.Button)) Close();
            GUI.matrix = previous;
            return;
        }
        int choices = story.currentChoices.Count;
        float width = Mathf.Min(860, w - 48);
        float x = (w - width) * .5f;
        float contentWidth = width - 40;
        float textHeight = Mathf.Max(42, RpgGuiTheme.Body.CalcHeight(new GUIContent(line ?? ""), contentWidth - 16) + 6);
        float visibleText = Mathf.Min(textHeight, 110);
        float choiceHeight = Mathf.Min(choices, 4) * 36;
        float height = 92 + visibleText + (choices > 0 ? choiceHeight + 12 : 34);
        float y = h - height - 20;
        RpgGuiTheme.Panel(new Rect(x, y, width, height));
        GUI.Label(new Rect(x + 20, y + 8, 150, 18), "DIÁLOGO", RpgGuiTheme.Small);
        GUI.Label(new Rect(x + 20, y + 24, contentWidth, 38), speaker, RpgGuiTheme.Title);
        RpgGuiTheme.Fill(new Rect(x + 20, y + 64, contentWidth, 1), RpgGuiTheme.Edge);
        Rect textRect = new Rect(x + 20, y + 70, contentWidth, visibleText);
        if (textHeight > visibleText)
        {
            lineScroll = RpgGuiTheme.BeginScroll(textRect, lineScroll, new Rect(0, 0, contentWidth - 18, textHeight + 20));
            GUI.Label(new Rect(0, 0, contentWidth - 20, textHeight + 20), line ?? "", RpgGuiTheme.Body);
            GUI.EndScrollView();
        }
        else GUI.Label(textRect, line ?? "", RpgGuiTheme.Body);
        float bottom = y + 72 + visibleText;
        if (choices == 0)
        {
            GUI.Label(new Rect(x + 20, bottom, contentWidth - 180, 26), "Esc · Cerrar", RpgGuiTheme.Small);
            if (GUI.Button(new Rect(x + width - 174, bottom, 154, 27), "E · Continuar", RpgGuiTheme.Button)) Advance();
        }
        else
        {
            Rect choicesRect = new Rect(x + 20, bottom, contentWidth, choiceHeight);
            if (choices > 4)
                choiceScroll = RpgGuiTheme.BeginScroll(choicesRect, choiceScroll, new Rect(0, 0, contentWidth - 18, choices * 36));
            for (int i = 0; i < choices; i++)
            {
                string label = (i + 1) + ". " + story.currentChoices[i].text;
                Rect row = choices > 4 ? new Rect(0, i * 36, contentWidth - 18, 32) :
                    new Rect(choicesRect.x, choicesRect.y + i * 36, contentWidth, 32);
                if (GUI.Button(row, label, RpgGuiTheme.Button))
                { Choose(i); break; }
            }
            if (choices > 4) GUI.EndScrollView();
        }
        GUI.matrix = previous;
    }
}
