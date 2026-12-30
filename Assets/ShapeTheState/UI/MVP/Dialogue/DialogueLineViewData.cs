namespace ShapeTheState.UI;

public record DialogueLineViewData(
    string SpeakerName,
    string Message,
    string[] Choices,
    string SkipPrompt,
    string WaitingPrompt,
    string ContinuePrompt);
