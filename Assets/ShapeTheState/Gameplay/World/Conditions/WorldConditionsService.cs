using System;
using System.Collections.Generic;
using System.Linq;
using SolarHarmony.CQS;

namespace ShapeTheState.Gameplay.World.Conditions;

public class WorldConditionsService(List<IQuery> handlers) : QueryExecutor<IWorldConditionSpec, bool>(handlers)
{
    public bool Evaluate(ConditionSet set)
    {
        if (set.Conditions == null)
            throw new ArgumentNullException(nameof(set.Conditions));

        if (set.Conditions.Count == 0)
            return true;

        return set.ConditionsMetWhen == WorldConditionType.AllMatch
            ? set.Conditions.All(EvaluateCondition)
            : set.Conditions.Any(EvaluateCondition);
    }

    public bool EvaluateCondition(IWorldConditionSpec condition)
    {
        if (condition == null)
            throw new ArgumentNullException(nameof(condition));

        return Execute(condition);
    }
}
