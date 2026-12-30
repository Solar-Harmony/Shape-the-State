using System;

namespace ShapeTheState.Gameplay;

public record ScheduleEntry<T>(T Payload, Action<T> OnExpiry);