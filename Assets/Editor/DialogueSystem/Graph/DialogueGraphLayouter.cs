using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class DialogueGraphLayouter
    {
        private const float ConditionTargetYOffset = 100f;
        private const float ConditionStepY = 120f;
        private const float ConditionHeaderOffset = 12f;
        private const float ConditionNodeX = -600f;
        
        private const float DialogueFirstNodeX = 400f;
        private const float DialogueNodeStepX = 600f;
        private const float DialogueNodeEstimatedHeight = 180f;
        
        private const float ChoiceSubtreePaddingY = 120f;
        private const float ChoiceNodeEstimatedHeight = 80f;
        private const float ChoiceNodeDefaultHeight = 150f;
        private const float ChoiceNodeBaseXOffset = 550f;
        private const float ChoiceNodeFollowUpXOffset = 450f;
        private const float ChoiceChildYOffset = 40f;
        
        private const float SideEffectStepY = 80f;
        private const float SideEffectPortYOffset = 60f;
        private const float SideEffectHeaderOffset = 12f;
        private const float SideEffectXOffset = 550f;
        private const float ChoiceShiftXWhenSideEffects = 380f;

        private Dictionary<Node, float> _heightCache;
        private HashSet<Node> _visitedNodes;
        private HashSet<Node> _heightVisited;
        private Dictionary<Port, List<Edge>> _sortedEdgesCache;

        public void AutoFormat(SequenceNode seqNode)
        {
            if (seqNode == null) return;

            _heightCache = new Dictionary<Node, float>();
            _visitedNodes = new HashSet<Node>();
            _heightVisited = new HashSet<Node>();
            _sortedEdgesCache = new Dictionary<Port, List<Edge>>();

            float currentY = 0f;
            seqNode.SetPosition(new Rect(new Vector2(0, currentY), seqNode.GetPosition().size));
            
            var conditionEdges = seqNode.ConditionPort.connections.ToList();
            if (conditionEdges.Count > 0)
            {
                float targetY = currentY + ConditionTargetYOffset;
                float startY = targetY - ConditionHeaderOffset - (conditionEdges.Count - 1) * (ConditionStepY / 2f);
                float condY = startY;
                foreach (var edge in conditionEdges)
                {
                    if (edge.output.node is ConditionNode condNode)
                    {
                        condNode.SetPosition(new Rect(new Vector2(ConditionNodeX, condY), condNode.GetPosition().size));
                        condY += ConditionStepY;
                    }
                }
            }
            
            var edges = seqNode.OutputPort.connections.ToList();
            if (edges.Count > 0 && edges[0].input.node is DialogueNode firstNode)
            {
                FormatNodes(firstNode, new Vector2(DialogueFirstNodeX, currentY));
            }
            
            _heightCache = null;
            _visitedNodes = null;
            _heightVisited = null;
            _sortedEdgesCache = null;
        }

        private List<Edge> GetSortedEdges(Port port, bool isOutputNode = false)
        {
            if (_sortedEdgesCache.TryGetValue(port, out var cachedEdges))
            {
                return cachedEdges;
            }

            var edges = port.connections.ToList();
            if (isOutputNode)
            {
                edges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
            }
            else
            {
                edges.Sort((a, b) => a.input.node.GetPosition().y.CompareTo(b.input.node.GetPosition().y));
            }
            
            _sortedEdgesCache[port] = edges;
            return edges;
        }

        private float GetNodeSubtreeHeight(DialogueNode node)
        {
            if (_heightCache.TryGetValue(node, out float cachedHeight))
            {
                return cachedHeight;
            }

            if (!_heightVisited.Add(node))
            {
                return DialogueNodeEstimatedHeight;
            }

            float height = 0f;
            var edges = GetSortedEdges(node.OutputPort);
            
            var choices = edges.Where(e => e.input.node is ChoiceNode).Select(e => e.input.node as ChoiceNode).ToList();
            if (choices.Count > 0)
            {
                foreach (var choice in choices)
                {
                    height += GetChoiceSubtreeHeight(choice) + ChoiceSubtreePaddingY;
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
                    height = DialogueNodeEstimatedHeight;
                }
            }
            
            _heightVisited.Remove(node);
            
            float finalHeight = Mathf.Max(DialogueNodeEstimatedHeight, height);
            _heightCache[node] = finalHeight;
            return finalHeight;
        }

        private float GetChoiceSubtreeHeight(ChoiceNode choiceNode)
        {
            if (_heightCache.TryGetValue(choiceNode, out float cachedHeight))
            {
                return cachedHeight;
            }

            if (!_heightVisited.Add(choiceNode))
            {
                return ChoiceNodeDefaultHeight;
            }
            
            float height = ChoiceNodeDefaultHeight;
            var edges = choiceNode.OutputPort.connections.ToList();
            if (edges.Count > 0 && edges[0].input.node is DialogueNode nextNode)
            {
                height = GetNodeSubtreeHeight(nextNode);
            }
            
            _heightVisited.Remove(choiceNode);
            
            _heightCache[choiceNode] = height;
            return height;
        }

        private float GetStandardDistanceX(Node fromNode, Node toNode, float customOffset = 0f)
        {
            // Abstraction for standard node distance calculation.
            // Currently falls back to old hardcoded offsets to preserve layout exactly, 
            // but can be safely upgraded to: `fromNode.layout.width + StandardGapX` later.
            return customOffset;
        }

        private float FormatNodes(DialogueNode startNode, Vector2 pos)
        {
            float totalHeight = 0f;
            Node currentNode = startNode;
            Vector2 currentPos = pos;

            while (currentNode != null)
            {
                if (!_visitedNodes.Add(currentNode)) break;

                currentNode.SetPosition(new Rect(currentPos, currentNode.GetPosition().size));
                
                if (currentNode is DialogueNode node)
                {
                    var edges = GetSortedEdges(node.OutputPort);
                    var choices = edges.Where(e => e.input.node is ChoiceNode).Select(e => e.input.node as ChoiceNode).ToList();
                    
                    if (choices.Count > 0)
                    {
                        float subtreeHeight = 0f;
                        foreach (var choice in choices)
                        {
                            subtreeHeight += GetChoiceSubtreeHeight(choice) + ChoiceSubtreePaddingY;
                        }
                        
                        float childY = currentPos.y - (subtreeHeight / 2f) + ChoiceChildYOffset;
                        
                        foreach (var choiceNode in choices)
                        {
                            float currentChoiceHeight = GetChoiceSubtreeHeight(choiceNode) + ChoiceSubtreePaddingY;
                            float sliceCenterY = childY + (currentChoiceHeight / 2f);
                            float choiceY = sliceCenterY - (ChoiceNodeEstimatedHeight / 2f);
                            
                            float xOffset = 0f;
                            var seEdges = GetSortedEdges(choiceNode.SideEffectPort, true);
                            
                            if (seEdges.Count > 0)
                            {
                                float sideEffectPortY = choiceY + SideEffectPortYOffset;
                                float seY = sideEffectPortY - SideEffectHeaderOffset - (seEdges.Count - 1) * (SideEffectStepY / 2f);
                                
                                foreach (var seEdge in seEdges)
                                {
                                    if (seEdge.output.node is SideEffectNode seNode)
                                    {
                                        float seX = currentPos.x + GetStandardDistanceX(node, seNode, SideEffectXOffset);
                                        seNode.SetPosition(new Rect(new Vector2(seX, seY), seNode.GetPosition().size));
                                        seY += SideEffectStepY;
                                    }
                                }
                                xOffset = ChoiceShiftXWhenSideEffects;
                            }
                            
                            float choiceX = currentPos.x + GetStandardDistanceX(node, choiceNode, ChoiceNodeBaseXOffset + xOffset);
                            choiceNode.SetPosition(new Rect(new Vector2(choiceX, choiceY), choiceNode.GetPosition().size));
                            
                            var choiceNextEdges = choiceNode.OutputPort.connections.ToList();
                            if (choiceNextEdges.Count > 0 && choiceNextEdges[0].input.node is DialogueNode choiceNextNode)
                            {
                                float followUpX = choiceX + GetStandardDistanceX(choiceNode, choiceNextNode, ChoiceNodeFollowUpXOffset);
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
                            currentPos.x += GetStandardDistanceX(node, nextDialogueEdge.input.node, DialogueNodeStepX);
                            totalHeight = Mathf.Max(totalHeight, DialogueNodeEstimatedHeight);
                            currentNode = nextDialogueEdge.input.node as DialogueNode;
                        }
                        else
                        {
                            totalHeight = Mathf.Max(totalHeight, ChoiceNodeDefaultHeight);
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