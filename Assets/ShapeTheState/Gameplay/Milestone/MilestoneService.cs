using System;
using System.Collections.Generic;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.GameplayLoop.Scheduler;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Utils.Maths;

namespace ShapeTheState.Gameplay.Milestone;

public record Milestone(MilestoneSpec Spec, int StartValue, int RequiredValue);
public class MilestoneScheduler(DayNightCycleController calendar) : Scheduler<Milestone>(calendar);
public record MilestoneResultReport(Milestone Milestone, bool Success);

public class MilestoneService(
    MilestoneScheduler scheduler, 
    WorldAttributesService attributes,
    SerializedArithmeticService arithmetic,
    SerializedComparator comparator
)
{
    public event Action<Milestone> OnMilestoneAssigned;
    public event Action<MilestoneResultReport> OnMilestoneCompleted;
    
    public void AssignMilestone(MilestoneSpec spec)
    {
        int startValue = attributes.GetAttribute(spec.TargetAttribute);
        int requiredValue = arithmetic.Compute(startValue, spec.StartOffsetOperator, spec.StartOffsetOperand);
        Milestone milestone = new Milestone(spec, startValue, requiredValue);
        scheduler.ScheduleIn(milestone, spec.DeadlineDays, OnMilestoneExpiry);
        OnMilestoneAssigned?.Invoke(milestone);
    }

    private void OnMilestoneExpiry(Milestone milestone)
    {
        int currentValue = attributes.GetAttribute(milestone.Spec.TargetAttribute);
        bool success = comparator.Compare(currentValue, milestone.Spec.TargetComparison, milestone.RequiredValue);
        List<MilestoneResult> results = success ? milestone.Spec.SuccessResults : milestone.Spec.FailureResults;
        
        ApplyMilestoneResults(results);
        MilestoneResultReport report = new(milestone, success);
        OnMilestoneCompleted?.Invoke(report);
    }

    private void ApplyMilestoneResults(List<MilestoneResult> results)
    {
        foreach (var result in results)
        {
            int currentValue = attributes.GetAttribute(result.Attribute);
            int newValue = arithmetic.Compute(currentValue, result.Operator, result.Operand);
            attributes.SetAttribute(result.Attribute, newValue);
        }
    }
}