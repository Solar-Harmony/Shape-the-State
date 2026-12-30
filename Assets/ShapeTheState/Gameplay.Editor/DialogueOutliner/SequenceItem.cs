namespace ShapeTheState.Gameplay.Editor;

internal sealed class SequenceItem
{
    public DialogueSequenceSO Sequence;
    public SequenceStatus Status = SequenceStatus.NotApplicable();
    public bool ForceEnabled;

    public string SpeakerName => Sequence.SpeakerSO != null ? Sequence.SpeakerSO.name : "—";
}
