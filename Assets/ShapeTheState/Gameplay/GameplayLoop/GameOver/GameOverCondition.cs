using System;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Utils.Maths;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.GameplayLoop;

[Serializable]
public class GameOverCondition
{
    public GameOutcome Outcome;
    public WorldAttributeSO Aspect;
    public ComparisonOperator Operator;
    public int TargetValue;
    public LocalizedString Reason;
}