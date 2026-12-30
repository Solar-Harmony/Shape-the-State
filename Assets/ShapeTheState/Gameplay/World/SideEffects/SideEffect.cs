using SolarHarmony.CQS;

namespace ShapeTheState.Gameplay;

public abstract class SideEffect<T> : Command<T> where T : ISideEffectDefinition;
