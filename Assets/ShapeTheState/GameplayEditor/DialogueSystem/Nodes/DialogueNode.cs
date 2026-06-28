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
        public System.Collections.Generic.List<Port> SpecialPromptPorts { get; } = new();

        public void MoveRow(VisualElement row, int offset)
        {
            var rows = mainContainer.Query<VisualElement>(className: "special-prompt-row").ToList();
            int oldIndex = rows.IndexOf(row);
            if (oldIndex < 0) return;

            int newIndex = oldIndex + offset;
            if (newIndex < 0 || newIndex >= rows.Count) return;

            GraphView.TriggerGraphViewChanged();

            var dataItem = Data.SpecialPrompts[oldIndex];
            Data.SpecialPrompts.RemoveAt(oldIndex);
            Data.SpecialPrompts.Insert(newIndex, dataItem);

            var portItem = SpecialPromptPorts[oldIndex];
            SpecialPromptPorts.RemoveAt(oldIndex);
            SpecialPromptPorts.Insert(newIndex, portItem);

            var targetRow = rows[newIndex];
            mainContainer.Remove(row);
            int newSiblingIndex = mainContainer.IndexOf(targetRow);
            
            if (newIndex > oldIndex) 
            {
                mainContainer.Insert(newSiblingIndex + 1, row);
            }
            else
            {
                mainContainer.Insert(newSiblingIndex, row);
            }

            if (Owner != null) EditorUtility.SetDirty(Owner);
            GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            base.BuildContextualMenu(evt);
            evt.menu.AppendAction("Add conditional prompt", a =>
            {
                Data.SpecialPrompts ??= new System.Collections.Generic.List<DialoguePromptCandidate>();
                Data.SpecialPrompts.Add(new DialoguePromptCandidate { Prompt = "New Conditional Prompt" });
                if (Owner != null) EditorUtility.SetDirty(Owner);
                var view = GraphView;
                var seq = view.CurrentSequence;
                view.Populate(seq); // Simplest way to redraw the node is to repopulate the graph
            });
        }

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

            Data.SpecialPrompts ??= new System.Collections.Generic.List<DialoguePromptCandidate>();
            if (Data.SpecialPrompts.Count > 0)
            {
                var sep = new VisualElement();
                sep.style.height = 1;
                sep.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 1f);
                sep.style.marginTop = 5;
                sep.style.marginBottom = 5;
                mainContainer.Add(sep);

                for (int i = 0; i < Data.SpecialPrompts.Count; i++)
                {
                    var cand = Data.SpecialPrompts[i];
                    var row = new VisualElement();
                    row.AddToClassList("special-prompt-row");
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.alignItems = Align.FlexStart;
                    
                    row.AddManipulator(new ContextualMenuManipulator(evt =>
                    {
                        evt.menu.AppendAction("Move up", a =>
                        {
                            MoveRow(row, -1);
                        }, a => Data.SpecialPrompts.IndexOf(cand) > 0 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);
                        
                        evt.menu.AppendAction("Move down", a =>
                        {
                            MoveRow(row, 1);
                        }, a => Data.SpecialPrompts.IndexOf(cand) < Data.SpecialPrompts.Count - 1 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);
                        
                        evt.menu.AppendSeparator();

                        evt.menu.AppendAction("Remove conditional prompt", a =>
                        {
                            var currentIndex = Data.SpecialPrompts.IndexOf(cand);
                            if (currentIndex >= 0)
                            {
                                Data.SpecialPrompts.RemoveAt(currentIndex);
                                if (Owner != null) EditorUtility.SetDirty(Owner);
                                var view = GraphView;
                                var seq = view.CurrentSequence;
                                view.Populate(seq);
                            }
                        });
                    }));
                    
                    row.RegisterCallback<KeyDownEvent>(evt =>
                    {
                        if (evt.keyCode == KeyCode.Delete)
                        {
                            var currentIndex = Data.SpecialPrompts.IndexOf(cand);
                            if (currentIndex >= 0)
                            {
                                Data.SpecialPrompts.RemoveAt(currentIndex);
                                if (Owner != null) EditorUtility.SetDirty(Owner);
                                var view = GraphView;
                                var seq = view.CurrentSequence;
                                view.Populate(seq);
                                evt.StopPropagation();
                            }
                        }
                    });

                    var candPort = CreatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
                    candPort.portName = "";
                    var portLabel = candPort.Q<Label>();
                    if (portLabel != null) portLabel.style.display = DisplayStyle.None;
                    row.Add(candPort);
                    SpecialPromptPorts.Add(candPort);

                    var candField = new TextField { value = cand.Prompt, multiline = true };
                    candField.style.flexGrow = 1;
                    candField.style.minWidth = 100;
                    candField.AddToClassList("dialogue-prompt-field");
                    candField.AddToClassList("dialogue-prompt-field-special");
                    BeautifyField(candField, 18);
                    candField.RegisterCallback<FocusInEvent>(evt => {
                        if (Owner != null) Undo.RecordObject(Owner, "Edit Special Prompt");
                    });
                    candField.RegisterValueChangedCallback(evt => {
                        cand.Prompt = evt.newValue;
                        if (Owner != null) EditorUtility.SetDirty(Owner);
                        GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
                    });
                    row.Add(candField);

                    mainContainer.Add(row);
                }
            }
            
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
            if (SpecialPromptPorts.Contains(thisPort))
                return otherNode is ConditionNode;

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
                if (SpecialPromptPorts.Contains(sourcePort))
                {
                    allowConditions = true;
                }
                else
                {
                    allowLines = true;
                    allowChoices = true;
                }
            }
        }

        public override int TraverseAndValidate(SerializedProperty property, int index)
        {
            if (index >= property.arraySize) return index;
            
            var elementProp = property.GetArrayElementAtIndex(index);
            
            var logs = new System.Collections.Generic.List<ArtificeToolkit.Editor.Artifice_Validator.ValidatorLog>();
            BaseNode.GetValidationErrorsRecursive(elementProp, logs, GetType());

            var specialPromptsProp = elementProp.FindPropertyRelative("SpecialPrompts");
            if (specialPromptsProp != null)
            {
                for (int i = 0; i < SpecialPromptPorts.Count; i++)
                {
                    if (i < specialPromptsProp.arraySize)
                    {
                        var candProp = specialPromptsProp.GetArrayElementAtIndex(i);
                        var conditionsProp = candProp.FindPropertyRelative("ConditionSet.Conditions");
                        var condEdges = SpecialPromptPorts[i].connections.ToList();

                        if (conditionsProp != null)
                        {
                            for (int c = 0; c < condEdges.Count; c++)
                            {
                                if (c < conditionsProp.arraySize && condEdges[c].output.node is BaseNode cNode)
                                {
                                    cNode.TraverseAndValidate(conditionsProp, c);
                                }
                            }
                        }
                    }
                }
            }

            SetValidationErrors(logs);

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

            for (int i = 0; i < Data.SpecialPrompts.Count; i++)
            {
                var cand = Data.SpecialPrompts[i];
                cand.ConditionSet ??= new DialogueConditions();
                cand.ConditionSet.Conditions ??= new System.Collections.Generic.List<DialogueCondition>();
                cand.ConditionSet.Conditions.Clear();

                var port = SpecialPromptPorts[i];
                var condEdges = port.connections.ToList();
                condEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
                foreach (var edge in condEdges)
                {
                    if (edge.output.node is BaseNode condNode)
                    {
                        condNode.TraverseAndRebuild(owner, cand.ConditionSet.Conditions);
                    }
                }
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
