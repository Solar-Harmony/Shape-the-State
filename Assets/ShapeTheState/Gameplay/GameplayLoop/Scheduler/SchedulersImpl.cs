namespace ShapeTheState.Gameplay;

public class SequenceDayScheduler(DayNightCycleController calendar) : Scheduler<DialogueSequenceSO>(calendar) {}
public class SequenceRepeatCooldownScheduler(DayNightCycleController calendar) : Scheduler<DialogueSequenceSO>(calendar);
