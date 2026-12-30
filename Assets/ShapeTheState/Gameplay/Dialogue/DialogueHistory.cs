using System.Collections.Generic;

namespace ShapeTheState.Gameplay;

public record DialogueHistoryEntry(int PlayCount, int LastPlayedDay);

public class DialogueHistory(DayNightCycleController calendar)
{
    private readonly Dictionary<DialogueSequenceSO, DialogueHistoryEntry> _playedSequences = new();

    public void RecordPlayed(DialogueSequenceSO sequence)
    {
        if (_playedSequences.TryGetValue(sequence, out DialogueHistoryEntry entry))
        {
            _playedSequences[sequence] = new DialogueHistoryEntry(entry.PlayCount + 1, calendar.CurrentDay);
        }
        else
        {
            _playedSequences[sequence] = new DialogueHistoryEntry(1, calendar.CurrentDay);
        }
    }
    
    public int GetPlayCount(DialogueSequenceSO sequence)
    {
        return _playedSequences.TryGetValue(sequence, out DialogueHistoryEntry data) ? data.PlayCount : 0;
    }

    public int GetLastPlayedDay(DialogueSequenceSO sequence)
    {
        return _playedSequences.TryGetValue(sequence, out DialogueHistoryEntry data) ? data.LastPlayedDay : 0;
    }
}
