using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Editor.DialogueSystem
{
    public abstract class ConditionNode : BaseNode
    {
        public Port OutputPort { get; }

        protected ConditionNode(DialogueGraphView graphView, string title, DialogueSequenceSO owner) : base(graphView, title, owner)
        {
            AddToClassList("condition-node");

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);
        }

        public override bool CanConnectTo(Port thisPort, Port otherPort, BaseNode otherNode)
        {
            if (otherNode is SequenceNode sn && otherPort == sn.ConditionPort) return true;
            return false;
        }

        public override void ConfigureSearchWindow(Port sourcePort, ref bool allowLines, ref bool allowChoices, ref bool allowConditions, ref bool allowSideEffects)
        {
            if (sourcePort.direction == Direction.Output)
            {
                allowConditions = false;
            }
        }

        public override void TraverseAndRebuild(DialogueSequenceSO owner, object context)
        {
            Owner = owner;
            if (context is List<DialogueCondition> conditions)
            {
                conditions.Add(GetData() as DialogueCondition);
            }
        }
    }
}
