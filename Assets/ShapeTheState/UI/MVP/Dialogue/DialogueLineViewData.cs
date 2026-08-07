namespace ShapeTheState.UI.Dialogue;

public record DialogueLineViewData(
    string SpeakerName,
    string Message,
    string[] Choices,
    string SkipPrompt,
    string WaitingPrompt,
    string ContinuePrompt);
