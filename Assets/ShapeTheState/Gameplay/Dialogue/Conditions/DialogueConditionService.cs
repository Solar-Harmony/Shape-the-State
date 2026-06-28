using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Kingdom;
using Zenject;

namespace ShapeTheState.Gameplay.Dialogue;

public class DialogueConditionService
{
    private readonly Dictionary<Type, IDialogueConditionSource> _sources;

    public DialogueConditionService(List<IDialogueConditionSource> evaluators)
    {
        _sources = evaluators.ToDictionary(e => e.ConditionType);
    }

    public bool Evaluate(DialogueConditions set)
    {
        return set.Type == DialogueConditionType.All 
            ? set.Conditions.All(Evaluate)
            : set.Conditions.Any(Evaluate);
    }

    private bool Evaluate(DialogueCondition condition)
    {
        var source = _sources[condition.GetType()];
        return EvaluateComparison(condition.Operator, source.GetValue(condition), condition.Value);
    }

    private static bool EvaluateComparison(ComparisonOperator op, int currentVal, int targetVal)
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