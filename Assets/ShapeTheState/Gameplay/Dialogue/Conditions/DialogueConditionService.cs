using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Kingdom;
using Zenject;

namespace ShapeTheState.Gameplay.Dialogue
{
    public class DialogueConditionService
    {
        [Inject] private KingdomAspectsService _aspectsService;
        [Inject] private DialogueHistoryService _historyService;

        public bool Evaluate(List<IDialogueCondition> conditions)
        {
            return conditions.All(Evaluate);
        }

        private bool Evaluate(IDialogueCondition condition)
        {
            if (condition is AspectCondition aspectCondition)
            {
                int currentVal = _aspectsService.GetAspect(aspectCondition.Aspect);
                return EvaluateComparison(aspectCondition.ComparisonOperator, currentVal, aspectCondition.Value);
            }

            if (condition is EventCountCondition eventCondition)
            {
                int currentVal = _historyService.GetPlayCount(eventCondition.Sequence);
                return EvaluateComparison(eventCondition.ComparisonOperator, currentVal, eventCondition.Count);
            }
            
            return true;
        }

        private bool EvaluateComparison(ComparisonOperator op, int currentVal, int targetVal)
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
}
