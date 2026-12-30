using System.Collections.Generic;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay;

[RegisterConfig("Dialogue")]
public class DialogueSequencePoolConfig : ScriptableObject
{
    public int MinSequencesPerDay = 5;
    public List<ScheduledSequence> ScheduledSequences = [];
}
