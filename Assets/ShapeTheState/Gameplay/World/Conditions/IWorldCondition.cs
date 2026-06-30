using System;

namespace ShapeTheState.Gameplay.World.Conditions;

public interface IWorldCondition
{
    Type ConditionType { get; }
    bool IsTrue(IWorldConditionSpec condition);
}