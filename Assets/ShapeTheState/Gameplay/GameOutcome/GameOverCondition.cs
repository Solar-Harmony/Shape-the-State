using System;

namespace ShapeTheState.Gameplay.Kingdom
{
    [Serializable]
    public enum GameOutcome
    {
        Victory,
        Defeat
    }
    
    [Serializable]
    public class GameOverCondition
    {
        public GameOutcome Outcome;
        public KingdomAspectSO Aspect;
        public int TargetValue;
        public string Reason;
    }
}