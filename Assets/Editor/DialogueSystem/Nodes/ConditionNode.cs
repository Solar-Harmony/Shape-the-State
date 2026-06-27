using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Editor.DialogueSystem
{
    public abstract class ConditionNode : BaseNode
    {
        public Port OutputPort { get; private set; }

        protected ConditionNode(DialogueGraphView graphView, string title, DialogueSequenceSO owner) : base(graphView, title, owner)
        {
            AddToClassList("condition-node");

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);
        }
    }
}