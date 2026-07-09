using System;

namespace ShapeTheState.Gameplay.GameplayLoop.Scheduler;

public record ScheduleEntry<T>(T Payload, Action<T> OnExpiry);