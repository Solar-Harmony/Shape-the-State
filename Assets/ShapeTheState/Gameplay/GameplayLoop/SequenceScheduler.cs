using System.Collections.Generic;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Utils;

namespace ShapeTheState.Gameplay.GameplayLoop;

/// <summary>
/// Schedules a sequence in N turns.
/// </summary>
public class SequenceScheduler(DayNightCycleController calendar, WorldConditionsService conditions)
{
    private Dictionary<int, List<DialogueSequenceSO>> _schedule = [];
    
    public List<DialogueSequenceSO> SequencesScheduledForToday
    {
        get
        {
            _schedule.TryGetValue(calendar.Today, out var sequences);
            return sequences;
        }
    }

    public void Schedule(DialogueSequenceSO sequence, int daysFromNow)
    {
        int key = calendar.Today + daysFromNow;
        _schedule.MultimapAdd(key, sequence);
    }
}