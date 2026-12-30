using System;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine.Localization;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable] [TypePickerName("Trigger game over")]
[MovedFrom(false, "ShapeTheState.Gameplay.World.SideEffects.Impl")]
public sealed class ScriptedGameOverSideEffectSpec : ISideEffectDefinition
{
    public GameOutcome Outcome = GameOutcome.Defeat;
    
    [LocalizedTable("Dialogues")]
    [LocalizedMaxLength(100)]
    public LocalizedString Reason;
}

public class ScriptedGameOverSideEffect(GameOutcomeManager outcomeService ) : SideEffect<ScriptedGameOverSideEffectSpec>
{
    protected override void Execute(ScriptedGameOverSideEffectSpec spec)
    {
        outcomeService.GameOver(spec.Outcome, spec.Reason.GetLocalizedString());
    }
}