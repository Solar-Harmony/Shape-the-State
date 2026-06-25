using System;
using ShapeTheState.Gameplay.Kingdom;

namespace ShapeTheState.Gameplay.Events
{
    [Serializable]
    public record ChangeKingdomState : IDialogueSideEffect
    {
        public KingdomAspectSO Aspect;
        public int Delta;
    }
}