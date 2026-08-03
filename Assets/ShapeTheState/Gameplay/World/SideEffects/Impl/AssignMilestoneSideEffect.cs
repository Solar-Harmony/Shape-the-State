using System;
using ShapeTheState.Gameplay.Milestone;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable]
public sealed class AssignMilestoneEffectSpec : ISideEffectDefinition
{
    public MilestoneSpec Milestone;
}

public class AssignMilestoneEffect(MilestoneService milestones) : SideEffect<AssignMilestoneEffectSpec>
{
    protected override void Execute(AssignMilestoneEffectSpec spec)
    {
        milestones.AssignMilestone(spec.Milestone);
    }
}