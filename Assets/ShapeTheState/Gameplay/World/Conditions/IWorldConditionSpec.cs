using SolarHarmony.CQS;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[MovedFrom(false, "ShapeTheState.Gameplay.World.Conditions")]
public interface IWorldConditionSpec : ICommandSpec
{
    string Describe();
}
