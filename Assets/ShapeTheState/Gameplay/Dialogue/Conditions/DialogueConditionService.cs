using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Kingdom;
using Zenject;

namespace ShapeTheState.Gameplay.Dialogue;

public class DialogueConditionService
{
    private readonly Dictionary<Type, IDialogueConditionEvaluator> _evaluators;

    public DialogueConditionService(List<IDialogueConditionEvaluator> evaluators)
    {
        _evaluators = evaluators.ToDictionary(e => e.ConditionType);
    }

    public bool Evaluate(List<IDialogueCondition> conditions)
    {
        return conditions.All(Evaluate);
    }

    private bool Evaluate(IDialogueCondition condition)
    {
        if (_evaluators.TryGetValue(condition.GetType(), out var evaluator))
        {
            return evaluator.Evaluate(condition);
        }
            
        return true;
    }

    public static bool EvaluateComparison(ComparisonOperator op, int currentVal, int targetVal)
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