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

        public void Populate(DialogueSequenceSO seq)
        {
            if (seq == null) return;
            
            var seqNode = new SequenceNode(_graphView, seq);
            seqNode.SetPosition(new Rect(new Vector2(0, 0), Vector2.zero));
            _graphView.AddElement(seqNode);

            if (seq.Conditions != null)
            {
                foreach (var cond in seq.Conditions)
                {
                    ConditionNode condNode = null;
                    if (cond is AspectCondition ac) condNode = new AspectConditionNode(_graphView, ac, seq);
                    else if (cond is EventCountCondition ec) condNode = new EventCountConditionNode(_graphView, ec, seq);
                    
                    if (condNode != null)
                    {
                        _graphView.AddElement(condNode);
                        Connect(condNode.OutputPort, seqNode.ConditionPort);
                    }
                }
            }

            DrawLines(seq.Lines, seq, seqNode.OutputPort, new Vector2(400, 0));
        }

        private float GetSubtreeHeight(List<DialogueLine> lines)
        {
            if (lines == null || lines.Count == 0) return 150;
            
            float height = 0;
            var firstLine = lines[0];
            if (firstLine.Choices != null && firstLine.Choices.Count > 0)
            {
                foreach (var choice in firstLine.Choices)
                {
                    height += GetSubtreeHeight(choice.FollowUpLines) + 120;
                }
            }
            else if (lines.Count > 1)
            {
                height = GetSubtreeHeight(lines.Skip(1).ToList());
            }
            else
            {
                height = 180;
            }
            return Mathf.Max(180, height);
        }

        private float DrawLines(List<DialogueLine> lines, DialogueSequenceSO owner, Port parentPort, Vector2 pos)
        {
            if (lines == null || lines.Count == 0) return 150;

            float totalHeight = 0;
            Port previousPort = parentPort;
            Vector2 currentPos = pos;

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var node = new DialogueNode(_graphView, line, owner);
                node.SetPosition(new Rect(currentPos, Vector2.zero));
                _graphView.AddElement(node);

                if (previousPort != null)
                {
                    Connect(previousPort, node.InputPort);
                }

                if (line.Choices != null && line.Choices.Count > 0)
                {
                    float subtreeHeight = 0;
                    foreach(var c in line.Choices) {
                        subtreeHeight += GetSubtreeHeight(c.FollowUpLines) + 120;
                    }
                    
                    float childY = currentPos.y - (subtreeHeight / 2f) + 100;
                    Port choicesPort = node.OutputPort;
                    
                    for (int j = 0; j < line.Choices.Count; j++)
                    {
                        var choice = line.Choices[j];
                        var choiceNode = new ChoiceNode(_graphView, choice, owner);
                        
                        float xOffset = 0;
                        if (choice.SideEffects != null && choice.SideEffects.Count > 0)
                        {
                            float seStepY = 80;
                            float seEstimatedHeight = 60;
                            float seTotalHeight = (choice.SideEffects.Count - 1) * seStepY + seEstimatedHeight;
                            float choiceNodeEstimatedHeight = 80;
                            float seY = childY + (choiceNodeEstimatedHeight / 2f) - (seTotalHeight / 2f);

                            foreach (var se in choice.SideEffects)
                            {
                                var seNode = new SideEffectNode(_graphView, se, owner);
                                seNode.SetPosition(new Rect(new Vector2(currentPos.x + 550, seY), Vector2.zero));
                                _graphView.AddElement(seNode);
                                Connect(seNode.OutputPort, choiceNode.SideEffectPort);
                                seY += seStepY;
                            }
                            xOffset = 380;
                        }

                        float choiceX = currentPos.x + 550 + xOffset;
                        choiceNode.SetPosition(new Rect(new Vector2(choiceX, childY), Vector2.zero));
                        _graphView.AddElement(choiceNode);
                        
                        Connect(choicesPort, choiceNode.InputPort);

                        List<DialogueLine> nextLines = choice.FollowUpLines != null && choice.FollowUpLines.Count > 0 
                            ? choice.FollowUpLines 
                            : null;

                        float followUpX = choiceX + 450;
                        float h = DrawLines(nextLines, owner, choiceNode.OutputPort, new Vector2(followUpX, childY));
                        childY += h + 120;
                    }

                    totalHeight = Mathf.Max(totalHeight, subtreeHeight);
                    return totalHeight;
                }
                else if (i + 1 < lines.Count)
                {
                    previousPort = node.OutputPort; 
                    currentPos.x += 600;
                    totalHeight = Mathf.Max(totalHeight, 180);
                }
                else
                {
                    totalHeight = Mathf.Max(totalHeight, 150);
                }
            }

            return totalHeight;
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
            owner.Conditions.Clear();
            var condEdges = seqNode.ConditionPort.connections.ToList();
            // Optional: sort conditions by Y pos so they match visually, though not strictly required
            condEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
            foreach (var edge in condEdges)
            {
                if (edge.output.node is ConditionNode condNode)
                {
                    owner.Conditions.Add(condNode.GetData() as IDialogueCondition);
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