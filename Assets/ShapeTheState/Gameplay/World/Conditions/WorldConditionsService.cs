using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Conditions;

public class WorldConditionsService
{
    private readonly Dictionary<Type, IWorldCondition> _sources;

    public WorldConditionsService(List<IWorldCondition> evaluators)
    {
        _sources = evaluators.ToDictionary(e => e.ConditionType);
    }

    public bool Evaluate(ConditionSet set)
    {
        Debug.Assert(set.Conditions != null, "Cannot evaluate null condition set.");

        if (set.Conditions.Count == 0)
            return true;
        
        return set.Type == WorldConditionType.All 
            ? set.Conditions.All(Evaluate)
            : set.Conditions.Any(Evaluate);
    }

    private bool Evaluate(IWorldConditionSpec condition)
    {
        Debug.Assert(condition != null, "Cannot evaluate null condition.");

        IWorldCondition evaluator = _sources[condition.GetType()];
        return evaluator.IsTrue(condition);
    }

    public static bool EvaluateComparison(int currentVal, ComparisonOperator op, int targetVal)
    {
        return op switch
        {
            ComparisonOperator.Equal => currentVal == targetVal,
            ComparisonOperator.NotEqual => currentVal != targetVal,
            ComparisonOperator.LessThan => currentVal < targetVal,
            ComparisonOperator.GreaterThan => currentVal > targetVal,
            ComparisonOperator.LessThanOrEqual => currentVal <= targetVal,
            ComparisonOperator.GreaterThanOrEqual => currentVal >= targetVal,
            _ => throw new ArgumentOutOfRangeException(nameof(op), op, null)
        };
    }
}