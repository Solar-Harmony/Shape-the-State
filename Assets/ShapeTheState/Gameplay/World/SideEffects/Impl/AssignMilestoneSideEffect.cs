using System;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using ShapeTheState.Gameplay.Milestone;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable] [TypePickerName("Assign a player milestone")]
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