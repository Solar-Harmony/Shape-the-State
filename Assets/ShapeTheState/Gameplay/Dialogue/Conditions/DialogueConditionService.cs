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

        public bool Evaluate(List<IDialogueCondition> conditions)
        {
            return conditions.All(Evaluate);
        }

        private bool Evaluate(IDialogueCondition condition)
        {
            if (condition is AspectCondition aspectCondition)
            {
                int currentVal = _aspectsService.GetAspect(aspectCondition.Aspect);
                return aspectCondition.ComparisonOperator switch
                {
                    ComparisonOperator.Equal => currentVal == aspectCondition.Value,
                    ComparisonOperator.NotEqual => currentVal != aspectCondition.Value,
                    ComparisonOperator.LessThan => currentVal < aspectCondition.Value,
                    ComparisonOperator.GreaterThan => currentVal > aspectCondition.Value,
                    ComparisonOperator.LessThanOrEqual => currentVal <= aspectCondition.Value,
                    ComparisonOperator.GreaterThanOrEqual => currentVal >= aspectCondition.Value,
                    _ => throw new ArgumentOutOfRangeException()
                };
            }
            
            return true;
        }
    }
}
