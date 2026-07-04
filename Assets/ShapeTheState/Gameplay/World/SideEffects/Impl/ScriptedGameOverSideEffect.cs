using System;
using ShapeTheState.Gameplay.GameplayLoop;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable]
public class ScriptedGameOverSideEffectSpec : ISideEffectDefinition
{
    public GameOutcome Outcome = GameOutcome.Defeat;
    public string Reason;
}

public class ScriptedGameOverSideEffect(GameOutcomeManager outcomeService ) : SideEffect<ScriptedGameOverSideEffectSpec>
{
    protected override void Execute(ScriptedGameOverSideEffectSpec spec)
    {
        outcomeService.GameOver(spec.Outcome, spec.Reason);
    }
}