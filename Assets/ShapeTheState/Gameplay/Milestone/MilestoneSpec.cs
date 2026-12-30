using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Utils;

namespace ShapeTheState.Gameplay;

/// <summary>
/// In [DeadlineDays] days, [Attribute] should be [Comparison] than [Start Value] [Operator] [Operand]
/// </summary>
[Serializable]
public class MilestoneSpec
{
    [BoxGroup("Setup")] [MeasureUnit("days")] [MinValue(0)] public int DeadlineDays;
    [BoxGroup("Setup")] public WorldAttributeSO TargetAttribute;
    [BoxGroup("Setup")] public ComparisonOperator TargetComparison;
    [BoxGroup("Setup")] public ArithmeticOperator StartOffsetOperator;
    [BoxGroup("Setup")] [MinValue(1)] public int StartOffsetOperand;
    
    [BoxGroup("Outcome")]
    public List<MilestoneResult> SuccessResults = [];
    
    [BoxGroup("Outcome")]
    public List<MilestoneResult> FailureResults = [];
}