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

            if (seq.Conditions != null)
            {
                foreach (var cond in seq.Conditions.Conditions)
                {
                    ConditionNode condNode = null;
                    if (cond is AspectCondition ac) condNode = new AspectConditionNode(_graphView, ac, seq);
                    else if (cond is EventCountCondition ec) condNode = new EventCountConditionNode(_graphView, ec, seq);
                    
                    if (condNode != null)
                    {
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

            // Rebuild conditions
            owner.Conditions.Conditions.Clear();
            var condEdges = seqNode.ConditionPort.connections.ToList();
            // Optional: sort conditions by Y pos so they match visually, though not strictly required
            condEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
            foreach (var edge in condEdges)
            {
                if (edge.output.node is ConditionNode condNode)
                {
                    owner.Conditions.Conditions.Add(condNode.GetData() as DialogueCondition);
                }
            }

            // Rebuild lines
            owner.Lines.Clear();
            var currentLines = new List<DialogueLine>();
            
            var edges = seqNode.OutputPort.connections.ToList();
            if (edges.Count > 0 && edges[0].input.node is DialogueNode firstNode)
            {
                TraverseAndRebuild(firstNode, currentLines, owner);
            }
            
            owner.Lines = currentLines;
            EditorUtility.SetDirty(owner);
        }

        private void TraverseAndRebuild(DialogueNode node, List<DialogueLine> currentList, DialogueSequenceSO owner)
        {
            if (node == null || node.Data == null) return;
            
            node.Owner = owner;
            currentList.Add(node.Data);
            
            node.Data.Choices ??= new List<DialogueChoice>();
            node.Data.Choices.Clear();

            var edges = node.OutputPort.connections.ToList();
            edges.Sort((a, b) => a.input.node.GetPosition().y.CompareTo(b.input.node.GetPosition().y));
            
            bool hasFollowUpDialogue = false;
            foreach (var edge in edges)
            {
                if (edge.input.node is DialogueNode nextDialogue)
                {
                    TraverseAndRebuild(nextDialogue, currentList, owner);
                    hasFollowUpDialogue = true;
                }
            }

            if (!hasFollowUpDialogue)
            {
                foreach (var edge in edges)
                {
                    if (edge.input.node is ChoiceNode choiceNode)
                    {
                        choiceNode.Owner = owner;
                        node.Data.Choices.Add(choiceNode.Data);
                        
                        var sideEffects = new List<IDialogueSideEffect>();
                        var seEdges = choiceNode.SideEffectPort.connections.ToList();
                        seEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
                        
                        foreach (var seEdge in seEdges)
                        {
                            if (seEdge.output.node is SideEffectNode seNode)
                            {
                                seNode.Owner = owner;
                                sideEffects.Add(seNode.Data);
                            }
                        }
                        choiceNode.Data.SideEffects ??= new List<IDialogueSideEffect>();
                        choiceNode.Data.SideEffects.Clear();
                        choiceNode.Data.SideEffects.AddRange(sideEffects);

                        choiceNode.Data.FollowUpLines ??= new List<DialogueLine>();
                        choiceNode.Data.FollowUpLines.Clear();

                        var choiceEdges = choiceNode.OutputPort.connections.ToList();
                        if (choiceEdges.Count > 0 && choiceEdges[0].input.node is DialogueNode choiceNextNode)
                        {
                            TraverseAndRebuild(choiceNextNode, choiceNode.Data.FollowUpLines, owner);
                        }
                    }
                }
            }
        }
    }
}