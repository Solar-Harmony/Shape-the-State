using System;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using ShapeTheState.Gameplay.Dialogue.Localization;
using ShapeTheState.Gameplay.GameplayLoop;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable] [TypePickerName("Trigger game over")]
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