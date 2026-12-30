using System;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable] [TypePickerName("Assign a player milestone")]
[MovedFrom(false, "ShapeTheState.Gameplay.World.SideEffects.Impl")]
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