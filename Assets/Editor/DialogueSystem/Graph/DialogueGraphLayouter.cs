using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class DialogueGraphLayouter
    {
        public void AutoFormat(SequenceNode seqNode)
        {
            if (seqNode == null) return;

            float currentY = 0;
            seqNode.SetPosition(new Rect(new Vector2(0, currentY), Vector2.zero));
            
            var conditionEdges = seqNode.ConditionPort.connections.ToList();
            if (conditionEdges.Count > 0)
            {
                float targetY = currentY + 100; // ConditionPort is below header and fields
                float stepY = 120;
                float startY = targetY - 12 - (conditionEdges.Count - 1) * (stepY / 2f);
                float condY = startY;
                foreach (var edge in conditionEdges)
                {
                    if (edge.output.node is ConditionNode condNode)
                    {
                        condNode.SetPosition(new Rect(new Vector2(-600, condY), Vector2.zero));
                        condY += stepY;
                    }
                }
            }
            
            var edges = seqNode.OutputPort.connections.ToList();
            if (edges.Count > 0 && edges[0].input.node is DialogueNode firstNode)
            {
                FormatNodes(firstNode, new Vector2(400, currentY));
            }
        }

        private float GetNodeSubtreeHeight(DialogueNode node)
        {
            float height = 0;
            var edges = node.OutputPort.connections.ToList();
            edges.Sort((a, b) => a.input.node.GetPosition().y.CompareTo(b.input.node.GetPosition().y));
            
            var choices = edges.Where(e => e.input.node is ChoiceNode).Select(e => e.input.node as ChoiceNode).ToList();
            if (choices.Count > 0)
            {
                foreach (var choice in choices)
                {
                    height += GetChoiceSubtreeHeight(choice) + 120;
                }
            }
            else
            {
                var nextDialogueEdge = edges.FirstOrDefault(e => e.input.node is DialogueNode);
                if (nextDialogueEdge != null)
                {
                    height = GetNodeSubtreeHeight(nextDialogueEdge.input.node as DialogueNode);
                }
                else
                {
                    height = 180;
                }
            }
            return Mathf.Max(180, height);
        }

        private float GetChoiceSubtreeHeight(ChoiceNode choiceNode)
        {
            var edges = choiceNode.OutputPort.connections.ToList();
            if (edges.Count > 0 && edges[0].input.node is DialogueNode nextNode)
            {
                return GetNodeSubtreeHeight(nextNode);
            }
            return 150;
        }

        private float FormatNodes(DialogueNode startNode, Vector2 pos)
        {
            float totalHeight = 0;
            Node currentNode = startNode;
            Vector2 currentPos = pos;

            var visited = new HashSet<Node>();

            while (currentNode != null)
            {
                if (visited.Contains(currentNode)) break;
                visited.Add(currentNode);

                currentNode.SetPosition(new Rect(currentPos, Vector2.zero));
                
                if (currentNode is DialogueNode node)
                {
                    var edges = node.OutputPort.connections.ToList();
                    edges.Sort((a, b) => a.input.node.GetPosition().y.CompareTo(b.input.node.GetPosition().y));
                    
                    var choices = edges.Where(e => e.input.node is ChoiceNode).Select(e => e.input.node as ChoiceNode).ToList();
                    
                    if (choices.Count > 0)
                    {
                        float subtreeHeight = 0;
                        foreach (var choice in choices)
                        {
                            subtreeHeight += GetChoiceSubtreeHeight(choice) + 120;
                        }
                        
                        float childY = currentPos.y - (subtreeHeight / 2f) + 40;
                        
                        foreach (var choiceNode in choices)
                        {
                            float choiceNodeEstimatedHeight = 80;
                            float currentChoiceHeight = GetChoiceSubtreeHeight(choiceNode) + 120;
                            float sliceCenterY = childY + (currentChoiceHeight / 2f);
                            float choiceY = sliceCenterY - (choiceNodeEstimatedHeight / 2f);
                            
                            float xOffset = 0;
                            var seEdges = choiceNode.SideEffectPort.connections.ToList();
                            seEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
                            
                            if (seEdges.Count > 0)
                            {
                                float seStepY = 80;
                                
                                // The SideEffectPort is located below the header and text field, roughly 60px from the top
                                float sideEffectPortY = choiceY + 60;
                                // Port is in header of SideEffectNode (+12px)
                                float seY = sideEffectPortY - 12 - (seEdges.Count - 1) * (seStepY / 2f);
                                
                                foreach (var seEdge in seEdges)
                                {
                                    if (seEdge.output.node is SideEffectNode seNode)
                                    {
                                        seNode.SetPosition(new Rect(new Vector2(currentPos.x + 550, seY), Vector2.zero));
                                        seY += seStepY;
                                    }
                                }
                                xOffset = 380;
                            }
                            
                            float choiceX = currentPos.x + 550 + xOffset;
                            choiceNode.SetPosition(new Rect(new Vector2(choiceX, choiceY), Vector2.zero));
                            
                            var choiceNextEdges = choiceNode.OutputPort.connections.ToList();
                            if (choiceNextEdges.Count > 0 && choiceNextEdges[0].input.node is DialogueNode choiceNextNode)
                            {
                                float followUpX = choiceX + 450;
                                // Align the tops so the header ports create a perfectly horizontal line
                                FormatNodes(choiceNextNode, new Vector2(followUpX, choiceY));
                            }
                            
                            childY += currentChoiceHeight;
                        }
                        
                        totalHeight = Mathf.Max(totalHeight, subtreeHeight);
                        currentNode = null;
                    }
                    else
                    {
                        var nextDialogueEdge = edges.FirstOrDefault(e => e.input.node is DialogueNode);
                        if (nextDialogueEdge != null)
                        {
                            currentPos.x += 600;
                            totalHeight = Mathf.Max(totalHeight, 180);
                            currentNode = nextDialogueEdge.input.node as DialogueNode;
                        }
                        else
                        {
                            totalHeight = Mathf.Max(totalHeight, 150);
                            currentNode = null;
                        }
                    }
                }
                else
                {
                    break;
                }
            }
            
            return totalHeight;
        }
    }
}