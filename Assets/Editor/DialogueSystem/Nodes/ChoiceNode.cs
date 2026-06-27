using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class ChoiceNode : BaseNode
    {
        public DialogueChoice Data { get; private set; }
        public Port InputPort { get; private set; }
        public Port OutputPort { get; private set; }
        public Port SideEffectPort { get; private set; }

        public ChoiceNode(DialogueGraphView graphView, DialogueChoice choice, DialogueSequenceSO owner) : base(graphView, "Choice", owner)
        {
            Data = choice;
            AddToClassList("choice-node");

            var promptField = new TextField { value = choice.Prompt };
            BeautifyField(promptField, 18, true);
            promptField.RegisterCallback<FocusInEvent>(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Edit Choice Prompt");
            });
            promptField.RegisterValueChangedCallback(evt => {
                Data.Prompt = evt.newValue;
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            mainContainer.Insert(1, promptField);

            InputPort = CreatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(bool)); // Changed to single to enforce tree structure
            InputPort.portName = "";
            MergePortToHeader(InputPort, true);

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);

            SideEffectPort = CreatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            SideEffectPort.portName = "Side Effects";
            inputContainer.Add(SideEffectPort);

            RefreshPorts();
        }

        public override object GetData() => Data;
    }
}