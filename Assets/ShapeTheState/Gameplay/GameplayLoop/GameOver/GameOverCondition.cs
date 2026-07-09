using System;
using ShapeTheState.Gameplay.World;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Utils.Maths;

namespace ShapeTheState.Gameplay.GameplayLoop;

[Serializable]
public class GameOverCondition
{
    public GameOutcome Outcome;
    public WorldAttributeSO Aspect;
    public ComparisonOperator Operator;
    public int TargetValue;
    public string Reason;
}