using System.Collections.Generic;
using ShapeTheState.Gameplay.GameplayLoop.Scheduler;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue;

[RegisterConfig("Dialogue")]
public class DialogueSequencePoolConfig : ScriptableObject
{
    public int MinSequencesPerDay = 5;
    public List<ScheduledSequence> ScheduledSequences = [];
}
