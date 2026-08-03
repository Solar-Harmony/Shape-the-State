using SolarHarmony.CQS;

namespace ShapeTheState.Gameplay.World.SideEffects;

public abstract class SideEffect<T> : Command<T> where T : ISideEffectDefinition;
