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
    private Sprite portrait;
    private string line;
    private int openedFrame;
    private bool active;
    private FangDialogueView view;
    private int choiceDirection;

    public static void Open(InkFile file, string speakerName, RecruitableCharacter recruitable = null, Sprite portrait = null)
    {
        if (file == null || !file.isCompiled || GameManager.Instance == null || SaveService.IsLoading ||
            GameManager.Instance.currentState != GameState.Exploration ||
            (SceneManagement.Instance != null && SceneManagement.Instance.IsTransitioning)) return;
        if (instance == null) instance = new GameObject("DialogueRunner").AddComponent<DialogueRunner>();
        instance.Begin(file, speakerName, recruitable, portrait);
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
        instance.portrait = recruitable.Portrait;
        instance.active = true;
        instance.openedFrame = Time.frameCount;
        GameManager.Instance.ChangeState(GameState.Dialogue);
        instance.RefreshView();
    }

    private void Begin(InkFile file, string speakerName, RecruitableCharacter recruitable, Sprite suppliedPortrait)
    {
        if (active) return;
        try
        {
            story = new Story(file.storyJson);
            story.BindExternalFunction<string>("has_flag", id => NarrativeProgress.HasFlag(id), true);
            story.BindExternalFunction<string>("quest_state", id => (int)NarrativeProgress.GetQuest(id), true);
            story.BindExternalFunction("can_recruit", () => recruitment != null && recruitment.RecruitmentIssue() == null, true);
            speaker = speakerName;
            portrait = suppliedPortrait != null ? suppliedPortrait : recruitable != null ? recruitable.Portrait : null;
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
        if (view != null && view.CompleteLine())
        {
            openedFrame = Time.frameCount;
            return;
        }
        try
        {
            while (story.canContinue)
            {
                string next = story.Continue().Trim();
                foreach (string tag in story.currentTags) ApplyTag(tag.Trim());
                if (!string.IsNullOrEmpty(next)) { line = next; RefreshView(); return; }
            }
            if (story.currentChoices.Count == 0) Close();
            else RefreshView();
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
        if (recruitmentPrompt && recruitment == null) { Close(); return; }
        int count = recruitmentPrompt ? (recruitment.RecruitmentIssue() == null ? 2 : 1) : story.currentChoices.Count;
        if (count > 0)
        {
            float axis = Input.GetAxisRaw("Vertical");
            int direction = axis > .6f ? -1 : axis < -.6f ? 1 : 0;
            if (direction != choiceDirection)
            {
                choiceDirection = direction;
                if (direction != 0) view?.Move(direction);
            }
            for (int i = 0; i < Mathf.Min(count, 9); i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { ChooseViewOption(i); return; }
            if (Input.GetButtonDown("Submit") || Input.GetKeyDown(KeyCode.E)) ChooseViewOption(view?.Focused ?? 0);
        }
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetButtonDown("Submit"))
            Advance();
    }

    private void RefreshView()
    {
        if (view == null) view = new FangDialogueView(transform);
        openedFrame = Time.frameCount;
        choiceDirection = 0;
        if (recruitmentPrompt)
        {
            string issue = recruitment != null ? recruitment.RecruitmentIssue() : "Aliado no disponible.";
            var choices = issue == null ? new[] { "Unir al grupo", "Cancelar" } : new[] { "Cerrar" };
            view.Show(speaker, issue ?? "¿Quieres incorporar a este personaje al grupo?", choices, ChooseViewOption, Close, portrait);
        }
        else if (story != null)
        {
            var choices = new System.Collections.Generic.List<string>();
            foreach (var choice in story.currentChoices) choices.Add(choice.text);
            view.Show(speaker, line, choices, ChooseViewOption, () => { if (Time.frameCount != openedFrame) Advance(); }, portrait);
        }
    }

    private void ChooseViewOption(int index)
    {
        if (!active || Time.frameCount == openedFrame) return;
        if (recruitmentPrompt)
        {
            if (recruitment != null && recruitment.RecruitmentIssue() == null && index == 0) ConfirmRecruitment();
            else Close();
        }
        else Choose(index);
    }

    private void Close()
    {
        active = false;
        view?.Hide();
        story = null;
        portrait = null;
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

}
