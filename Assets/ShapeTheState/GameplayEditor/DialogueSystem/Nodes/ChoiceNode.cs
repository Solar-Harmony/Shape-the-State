using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;
using System.Linq;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class ChoiceNode : BaseNode
    {
        public DialogueChoice Data { get; }
        public Port InputPort { get; }
        public Port OutputPort { get; }
        public Port SideEffectPort { get; }

        public ChoiceNode(DialogueGraphView graphView, DialogueChoice choice, DialogueSequenceSO owner) : base(graphView, "Choice", owner)
        {
            Data = choice;
            AddToClassList("choice-node");

            var promptField = new TextField { value = choice.Prompt };
            BeautifyField(promptField, 18);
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

        public override bool CanConnectTo(Port thisPort, Port otherPort, BaseNode otherNode)
        {
            if (otherNode is DialogueNode) return !thisPort.connections.Any();
            return false;
        }

        public override void ConfigureSearchWindow(Port sourcePort, ref bool allowLines, ref bool allowChoices, ref bool allowConditions, ref bool allowSideEffects)
        {
            if (sourcePort.direction == Direction.Output)
            {
                allowLines = true;
            }
            else
            {
                if (sourcePort == SideEffectPort) allowSideEffects = true;
                else allowLines = true;
            }
        }

        public override int TraverseAndValidate(SerializedProperty property, int index)
        {
            if (index >= property.arraySize) return index;

            var choiceProp = property.GetArrayElementAtIndex(index);
            ValidateSelf(choiceProp, GetType());

            var sideEffectsProp = choiceProp.FindPropertyRelative("SideEffects");
            var seEdges = SideEffectPort.connections.ToList();
            seEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
            
            if (sideEffectsProp != null)
            {
                for (int seIndex = 0; seIndex < seEdges.Count; seIndex++)
                {
                    if (seIndex < sideEffectsProp.arraySize && seEdges[seIndex].output.node is BaseNode seNode)
                    {
                        seNode.ValidateSelf(sideEffectsProp.GetArrayElementAtIndex(seIndex), seNode.GetType());
                    }
                }
            }

            var followUpsProp = choiceProp.FindPropertyRelative("FollowUpLines");
            var choiceEdges = OutputPort.connections.ToList();
            if (choiceEdges.Count > 0 && choiceEdges[0].input.node is BaseNode choiceNextNode && followUpsProp != null)
            {
                choiceNextNode.TraverseAndValidate(followUpsProp, 0);
            }
            return index;
        }

        public override void TraverseAndRebuild(DialogueSequenceSO owner, object context)
        {
            Owner = owner;
            if (context is System.Collections.Generic.List<DialogueChoice> choices)
            {
                choices.Add(Data);
            }

            Data.SideEffects ??= new System.Collections.Generic.List<IDialogueSideEffect>();
            Data.SideEffects.Clear();
            
            var seEdges = SideEffectPort.connections.ToList();
            seEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
            foreach (var seEdge in seEdges)
            {
                if (seEdge.output.node is BaseNode seNode)
                {
                    seNode.TraverseAndRebuild(owner, Data.SideEffects);
                }
            }

            Data.FollowUpLines ??= new System.Collections.Generic.List<DialogueLine>();
            Data.FollowUpLines.Clear();

            var choiceEdges = OutputPort.connections.ToList();
            if (choiceEdges.Count > 0 && choiceEdges[0].input.node is BaseNode choiceNextNode && choiceNextNode is DialogueNode)
            {
                choiceNextNode.TraverseAndRebuild(owner, Data.FollowUpLines);
            }
        }
    }
}
