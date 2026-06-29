using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class DialogueGraphSerializer
    {
        private static readonly Dictionary<Type, Func<DialogueGraphView, ICondition, DialogueSequenceSO, ConditionNode>> ConditionNodeFactory = new()
        {
            { typeof(AspectCondition), (view, cond, seq) => new AspectConditionNode(view, cond as AspectCondition, seq) },
            { typeof(SequenceCountCondition), (view, cond, seq) => new EventCountConditionNode(view, cond as SequenceCountCondition, seq) },
            { typeof(HasTagsCondition), (view, cond, seq) => new HasTagConditionNode(view, cond as HasTagsCondition, seq) }
        };

        private readonly DialogueGraphView _graphView;

        public DialogueGraphSerializer(DialogueGraphView graphView)
        {
            _graphView = graphView;
        }

        private float _tempY = 0;

        public void Populate(DialogueSequenceSO seq)
        {
            if (seq == null) return;
            
            _tempY = 0;
            var seqNode = new SequenceNode(_graphView, seq);
            seqNode.SetPosition(new Rect(new Vector2(0, _tempY), Vector2.zero));
            _tempY += 100;
            _graphView.AddElement(seqNode);

            if (seq.Conditions != null && seq.Conditions.Conditions != null)
            {
                foreach (var cond in seq.Conditions.Conditions)
                {
                    if (cond != null && ConditionNodeFactory.TryGetValue(cond.GetType(), out var factory))
                    {
                        var condNode = factory(_graphView, cond, seq);
                        condNode.SetPosition(new Rect(new Vector2(0, _tempY), Vector2.zero));
                        _tempY += 100;
                        _graphView.AddElement(condNode);
                        Connect(condNode.OutputPort, seqNode.ConditionPort);
                    }
                }
            }

            CreateNodesLogical(seq.Lines, seq, seqNode.OutputPort);
            
            _graphView.AutoFormat();
        }

        private void CreateNodesLogical(List<DialogueLine> lines, DialogueSequenceSO owner, Port parentPort)
        {
            if (lines == null) return;

            Port previousPort = parentPort;

            foreach (var line in lines)
            {
                var node = new DialogueNode(_graphView, line, owner);
                node.SetPosition(new Rect(new Vector2(0, _tempY), Vector2.zero));
                _tempY += 100;
                _graphView.AddElement(node);

                if (previousPort != null)
                {
                    Connect(previousPort, node.InputPort);
                }

                if (line.SpecialPrompts != null)
                {
                    for (int i = 0; i < line.SpecialPrompts.Count; i++)
                    {
                        var cand = line.SpecialPrompts[i];
                        if (cand.ConditionSet != null && cand.ConditionSet.Conditions != null)
                        {
                            foreach (var cond in cand.ConditionSet.Conditions)
                            {
                                if (cond != null && ConditionNodeFactory.TryGetValue(cond.GetType(), out var factory))
                                {
                                    var condNode = factory(_graphView, cond, owner);
                                    condNode.SetPosition(new Rect(new Vector2(-250, _tempY), Vector2.zero));
                                    _tempY += 100;
                                    _graphView.AddElement(condNode);
                                    Connect(condNode.OutputPort, node.SpecialPromptPorts[i]);
                                }
                            }
                        }
                    }
                }

                if (line.Choices != null && line.Choices.Count > 0)
                {
                    Port choicesPort = node.OutputPort;
                    
                    foreach (var choice in line.Choices)
                    {
                        var choiceNode = new ChoiceNode(_graphView, choice, owner);
                        choiceNode.SetPosition(new Rect(new Vector2(0, _tempY), Vector2.zero));
                        _tempY += 100;
                        _graphView.AddElement(choiceNode);
                        
                        if (choice.SideEffects != null)
                        {
                            foreach (var se in choice.SideEffects)
                            {
                                var seNode = new SideEffectNode(_graphView, se, owner);
                                seNode.SetPosition(new Rect(new Vector2(0, _tempY), Vector2.zero));
                                _tempY += 100;
                                _graphView.AddElement(seNode);
                                Connect(seNode.OutputPort, choiceNode.SideEffectPort);
                            }
                        }
                        
                        Connect(choicesPort, choiceNode.InputPort);

                        if (choice.FollowUpLines != null && choice.FollowUpLines.Count > 0)
                        {
                            CreateNodesLogical(choice.FollowUpLines, owner, choiceNode.OutputPort);
                        }
                    }
                    return; // Tree branches out, so we exit this sequential loop
                }
                
                previousPort = node.OutputPort; 
            }
        }

        private void Connect(Port output, Port input)
        {
            if (output == null || input == null) return;
            var edge = new Edge { output = output, input = input };
            edge.input.Connect(edge);
            edge.output.Connect(edge);
            _graphView.AddElement(edge);
        }

        public void SyncSOFromGraph(DialogueSequenceSO owner)
        {
            if (owner == null) return;
            
            var seqNode = _graphView.graphElements.ToList().OfType<SequenceNode>().FirstOrDefault();
            if (seqNode == null) return;

            Undo.RecordObject(owner, "Update Sequence Graph");

            seqNode.TraverseAndRebuild(owner, null);
            
            EditorUtility.SetDirty(owner);
        }
    }
}
