using SolarHarmony.CQS;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[MovedFrom(false, "ShapeTheState.Gameplay.World.SideEffects")]
public abstract class SideEffect<T> : Command<T> where T : ISideEffectDefinition;
