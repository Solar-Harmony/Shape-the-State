using System;
using ShapeTheState.Utils;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay;

[Serializable]
public class GameOverCondition
{
    public GameOutcome Outcome;
    public WorldAttributeSO Aspect;
    public ComparisonOperator Operator;
    public int TargetValue;
    [LocalizedTable("GeneralGameplay")]
    public LocalizedString Reason;
}