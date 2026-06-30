using System;
using ShapeTheState.Gameplay.World;
using ShapeTheState.Gameplay.World.Attributes;

namespace ShapeTheState.Gameplay.GameplayLoop;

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
    public WorldAttributeSO Aspect;
    public int TargetValue;
    public string Reason;
}