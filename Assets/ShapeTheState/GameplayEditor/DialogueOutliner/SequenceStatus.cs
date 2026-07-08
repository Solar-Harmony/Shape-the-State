using UnityEngine;

namespace ShapeTheState.GameplayEditor.DialogueOutliner;

public sealed class SequenceStatus(OutlinerStatus type, string text, Color color, int? day = null, bool hasConditionDetails = false)
{
    public OutlinerStatus Type => type;
    public string Text => text;
    public Color Color => color;
    public int? Day => day;
    public bool HasConditionDetails => hasConditionDetails;

    private static readonly Color Green = new(0.25f, 0.80f, 0.25f);
    private static readonly Color Cyan  = new(0.25f, 0.80f, 0.85f);
    private static readonly Color Amber = new(0.85f, 0.75f, 0.20f);
    private static readonly Color Red   = new(0.85f, 0.20f, 0.20f);
    private static readonly Color Gray  = new(0.50f, 0.50f, 0.50f);

    public static SequenceStatus Invalid()         => new(OutlinerStatus.NotApplicable, "Invalid", Red, hasConditionDetails: true);
    public static SequenceStatus NotApplicable()    => new(OutlinerStatus.NotApplicable, "N/A", Gray);
    public static SequenceStatus Playing()          => new(OutlinerStatus.Playing, "Playing", Cyan);
    public static SequenceStatus Available()        => new(OutlinerStatus.Available, "Available", Green);
    public static SequenceStatus Scheduled(int d)   => new(OutlinerStatus.Scheduled, $"Day {d}", Amber, day: d);
    public static SequenceStatus FailedOnSchedule() => new(OutlinerStatus.FailedOnSchedule, "Blocked (schedule)", Red, hasConditionDetails: true);
    public static SequenceStatus ConditionsUnmet()  => new(OutlinerStatus.ConditionsUnmet, "Unmet", Red, hasConditionDetails: true);
    public static SequenceStatus PendingEnable(int d) => new(OutlinerStatus.PendingEnable, $"Re-enables Day {d}", Amber, day: d);
    public static SequenceStatus Disabled()         => new(OutlinerStatus.Disabled, "Disabled", Gray);
}
