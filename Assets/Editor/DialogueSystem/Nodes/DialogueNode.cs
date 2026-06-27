using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class DialogueNode : BaseNode
    {
        public DialogueLine Data { get; private set; }
        public Port InputPort { get; private set; }
        public Port OutputPort { get; private set; }

        public DialogueNode(DialogueGraphView graphView, DialogueLine line, DialogueSequenceSO owner) : base(graphView, "Dialogue Line", owner)
        {
            Data = line;
            AddToClassList("dialogue-node");

            var promptField = new TextField { value = line.Prompt, multiline = true };
            BeautifyField(promptField, 18, true);
            promptField.AddToClassList("dialogue-prompt-field");
            promptField.RegisterCallback<FocusInEvent>(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Edit Prompt");
            });
            promptField.RegisterValueChangedCallback(evt => {
                Data.Prompt = evt.newValue;
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            mainContainer.Insert(1, promptField);
            
            InputPort = CreatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(bool)); // Single capacity to enforce tree structure
            InputPort.portName = "";
            MergePortToHeader(InputPort, true);

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);
            
            RefreshPorts();
        }

        public override object GetData() => Data;
    }
}