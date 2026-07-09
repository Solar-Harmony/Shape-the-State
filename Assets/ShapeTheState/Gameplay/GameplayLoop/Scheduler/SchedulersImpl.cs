using ShapeTheState.Gameplay.Dialogue.Sequence;

namespace ShapeTheState.Gameplay.GameplayLoop.Scheduler;

public class SequenceDayScheduler(DayNightCycleController calendar) : Scheduler<DialogueSequenceSO>(calendar) {}
public class SequenceRepeatCooldownScheduler(DayNightCycleController calendar) : Scheduler<DialogueSequenceSO>(calendar);
