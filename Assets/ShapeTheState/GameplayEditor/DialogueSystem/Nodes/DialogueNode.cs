using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;
using System.Linq;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class DialogueNode : BaseNode
    {
        public DialogueLine Data { get; }
        public Port InputPort { get; }
        public Port OutputPort { get; }

        public DialogueNode(DialogueGraphView graphView, DialogueLine line, DialogueSequenceSO owner) : base(graphView, "Dialogue Line", owner)
        {
            Data = line;
            AddToClassList("dialogue-node");

            var promptField = new TextField { value = line.Prompt, multiline = true };
            BeautifyField(promptField, 18);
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

        public override bool CanConnectTo(Port thisPort, Port otherPort, BaseNode otherNode)
        {
            if (otherNode is ChoiceNode cn && otherPort == cn.InputPort)
                return !thisPort.connections.Any(c => c.input.node is DialogueNode);
            if (otherNode is DialogueNode)
                return !thisPort.connections.Any();
            return false;
        }

        public override void ConfigureSearchWindow(Port sourcePort, ref bool allowLines, ref bool allowChoices, ref bool allowConditions, ref bool allowSideEffects)
        {
            if (sourcePort.direction == Direction.Output)
            {
                allowLines = true;
                allowChoices = true;
            }
            else
            {
                allowLines = true;
                allowChoices = true;
            }
        }

        public override int TraverseAndValidate(SerializedProperty property, int index)
        {
            if (index >= property.arraySize) return index;
            
            var elementProp = property.GetArrayElementAtIndex(index);
            ValidateSelf(elementProp, GetType());

            var choicesProp = elementProp.FindPropertyRelative("Choices");
            
            var edges = OutputPort.connections.ToList();
            edges.Sort((a, b) => a.input.node.GetPosition().y.CompareTo(b.input.node.GetPosition().y));
            
            bool hasFollowUpDialogue = false;
            foreach (var edge in edges)
            {
                if (edge.input.node is BaseNode nextDialogue && nextDialogue is DialogueNode)
                {
                    index = nextDialogue.TraverseAndValidate(property, index + 1);
                    hasFollowUpDialogue = true;
                }
            }

            if (!hasFollowUpDialogue && choicesProp != null)
            {
                int choiceIndex = 0;
                foreach (var edge in edges)
                {
                    if (edge.input.node is BaseNode choiceNode && choiceNode is ChoiceNode)
                    {
                        if (choiceIndex < choicesProp.arraySize)
                        {
                            choiceNode.TraverseAndValidate(choicesProp, choiceIndex);
                        }
                        choiceIndex++;
                    }
                }
            }
            return index;
        }

        public override void TraverseAndRebuild(DialogueSequenceSO owner, object context)
        {
            Owner = owner;
            var list = context as System.Collections.Generic.List<DialogueLine>;
            if (list != null)
            {
                list.Add(Data);
            }

            Data.Choices ??= new System.Collections.Generic.List<DialogueChoice>();
            Data.Choices.Clear();

            var edges = OutputPort.connections.ToList();
            edges.Sort((a, b) => a.input.node.GetPosition().y.CompareTo(b.input.node.GetPosition().y));

            bool hasFollowUpDialogue = false;
            foreach (var edge in edges)
            {
                if (edge.input.node is BaseNode nextNode && nextNode is DialogueNode)
                {
                    nextNode.TraverseAndRebuild(owner, list);
                    hasFollowUpDialogue = true;
                }
            }

            if (!hasFollowUpDialogue)
            {
                foreach (var edge in edges)
                {
                    if (edge.input.node is BaseNode childNode && childNode is ChoiceNode)
                    {
                        childNode.TraverseAndRebuild(owner, Data.Choices);
                    }
                }
            }
        }
    }
}
