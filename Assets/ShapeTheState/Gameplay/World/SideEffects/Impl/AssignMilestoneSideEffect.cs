using System;
using SolarHarmony.ArtificeToolkitExtensions;

namespace ShapeTheState.Gameplay;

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