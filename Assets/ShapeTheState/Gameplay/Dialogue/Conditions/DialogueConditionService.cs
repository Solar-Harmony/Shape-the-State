using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Kingdom;
using Zenject;

namespace ShapeTheState.Gameplay.Dialogue;

public class DialogueConditionService
{
    private readonly Dictionary<Type, IConditionEvaluator> _sources;

    public DialogueConditionService(List<IConditionEvaluator> evaluators)
    {
        _sources = evaluators.ToDictionary(e => e.ConditionType);
    }

    public bool Evaluate(ConditionSet set)
    {
        if (set?.Conditions == null || set.Conditions.Count == 0) return true;
        
        return set.Type == DialogueConditionType.All 
            ? set.Conditions.All(Evaluate)
            : set.Conditions.Any(Evaluate);
    }

    private bool Evaluate(ICondition condition)
    {
        if (condition == null) return true;
        
        if (!_sources.TryGetValue(condition.GetType(), out IConditionEvaluator evaluator))
        {
            return true;
        }
        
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