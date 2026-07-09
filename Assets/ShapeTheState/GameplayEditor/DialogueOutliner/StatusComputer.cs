using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.GameplayLoop.Scheduler;
using ShapeTheState.Gameplay.World.Conditions;

namespace ShapeTheState.GameplayEditor.DialogueOutliner;

internal static class StatusComputer
{
    public static SequenceStatus Compute(
        DialogueSequenceSO seq,
        WorldConditionsService conditions,
        DialogueHistory history,
        DialogueSequencePool sequenceses,
        SequenceDayScheduler scheduleScheduler,
        SequenceRepeatCooldownScheduler sequenceRepeatCooldownScheduler,
        DialoguePlayer dialogue,
        DayNightCycleController calendar)
    {
        bool anyConditions = seq.Conditions?.Conditions is { Count: > 0 };
        bool condPass;

        if (anyConditions)
        {
            try
            {
                foreach (var cond in seq.Conditions.Conditions)
                    cond.Describe();
            }
            catch
            {
                return SequenceStatus.Invalid();
            }

            if (conditions == null)
                return SequenceStatus.NotApplicable();

            try
            {
                condPass = conditions.Evaluate(seq.Conditions);
            }
            catch
            {
                return SequenceStatus.Invalid();
            }
        }
        else
        {
            if (conditions == null)
                return SequenceStatus.NotApplicable();
            condPass = true;
        }

        int today = calendar.CurrentDay;
        int scheduledDay = scheduleScheduler.GetDueDay(seq);
        int reEnableDay = sequenceRepeatCooldownScheduler.GetDueDay(seq);
        bool inPool = sequenceses.IsAvailable(seq);
        bool playedToday = history.GetLastPlayedDay(seq) == today && history.GetPlayCount(seq) > 0;

        if (dialogue.CurrentSequence == seq)
            return SequenceStatus.Playing();

        if (playedToday)
        {
            if (!seq.Repeatable)
                return SequenceStatus.Disabled();

            if (reEnableDay > today)
                return SequenceStatus.PendingEnable(reEnableDay);

            if (inPool)
                return SequenceStatus.Available();

            return SequenceStatus.Disabled();
        }

        if (scheduledDay == today)
        {
            if (condPass && inPool)   return SequenceStatus.Available();
            if (!condPass)            return SequenceStatus.FailedOnSchedule();
            return SequenceStatus.Scheduled(today);
        }

        if (scheduledDay > today)
            return SequenceStatus.Scheduled(scheduledDay);

        if (reEnableDay > today)
            return SequenceStatus.PendingEnable(reEnableDay);

        if (!seq.Repeatable && history.GetPlayCount(seq) > 0)
            return SequenceStatus.Disabled();

        if (!condPass)
            return SequenceStatus.ConditionsUnmet();

        if (inPool)
            return SequenceStatus.Available();

        return SequenceStatus.Disabled();
    }
}
