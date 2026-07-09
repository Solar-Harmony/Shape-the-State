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
        if (set.Conditions == null)
            throw new ArgumentNullException(nameof(set.Conditions));

        if (set.Conditions.Count == 0)
            return true;
        
        return set.ConditionsMetWhen == WorldConditionType.AllMatch 
            ? set.Conditions.All(Evaluate)
            : set.Conditions.Any(Evaluate);
    }

    public bool EvaluateCondition(IWorldConditionSpec condition)
    {
        if (condition == null)
            throw new ArgumentNullException(nameof(condition));

        Type type = condition.GetType();
        _sources.TryGetValue(type, out IWorldCondition evaluator);
        if (evaluator == null)
            throw new InvalidOperationException($"Condition not registered: '{type.Name}'");
        
        return evaluator.IsTrue(condition);
    }

    private bool Evaluate(IWorldConditionSpec condition) => EvaluateCondition(condition);
}