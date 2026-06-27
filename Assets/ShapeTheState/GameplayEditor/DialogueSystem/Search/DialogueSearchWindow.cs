using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Events;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class DialogueSearchWindow : ScriptableObject, ISearchWindowProvider
    {
        private DialogueGraphView _graphView;
        private Port _sourcePort;

        public void Init(DialogueGraphView graphView, Port sourcePort)
        {
            _graphView = graphView;
            _sourcePort = sourcePort;
        }

        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            var tree = new List<SearchTreeEntry>
            {
                new SearchTreeGroupEntry(new GUIContent("Create Node"), 0)
            };

            bool allowLines = true, allowChoices = true, allowConditions = true, allowSideEffects = true;

            if (_sourcePort != null)
            {
                var sourceNode = _sourcePort.node;
                allowLines = allowChoices = allowConditions = allowSideEffects = false;

                if (_sourcePort.direction == Direction.Output)
                {
                    if (sourceNode is DialogueNode || sourceNode is ChoiceNode || sourceNode is SequenceNode)
                    {
                        allowLines = true;
                        allowChoices = sourceNode is DialogueNode;
                    }
                    else if (sourceNode is ConditionNode)
                    {
                        // Output of Condition goes to Sequence Node (not allowed to create a new sequence from search usually, but let's allow condition -> nothing)
                        allowConditions = false; 
                    }
                    else if (sourceNode is SideEffectNode)
                    {
                        allowChoices = true;
                    }
                }
                else // Input Port
                {
                    if (sourceNode is ChoiceNode cn && _sourcePort == cn.SideEffectPort)
                    {
                        allowSideEffects = true;
                    }
                    else if (sourceNode is ChoiceNode)
                    {
                        allowLines = true;
                    }
                    else if (sourceNode is DialogueNode)
                    {
                        allowLines = true;
                        allowChoices = true;
                    }
                    else if (sourceNode is SequenceNode sn && _sourcePort == sn.ConditionPort)
                    {
                        allowConditions = true;
                    }
                    else if (sourceNode is SequenceNode)
                    {
                        allowConditions = true; // For conditions
                    }
                }
            }

            if (allowLines)
                tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Line")) { level = 1, userData = "line" });
            if (allowChoices)
                tree.Add(new SearchTreeEntry(new GUIContent("Choice")) { level = 1, userData = "choice" });
            
            if (allowConditions)
            {
                tree.Add(new SearchTreeGroupEntry(new GUIContent("Conditions"), 1));
                tree.Add(new SearchTreeEntry(new GUIContent("Aspect Check")) { level = 2, userData = "aspect_cond" });
                tree.Add(new SearchTreeEntry(new GUIContent("Play Count")) { level = 2, userData = "play_cond" });
            }

            if (allowSideEffects)
            {
                tree.Add(new SearchTreeGroupEntry(new GUIContent("Side Effects"), 1));
                tree.Add(new SearchTreeEntry(new GUIContent("Kingdom State Change")) { level = 2, userData = "side_effect" });
            }

            return tree;
        }

        public bool OnSelectEntry(SearchTreeEntry entry, SearchWindowContext context)
        {
            Vector2 mousePos = _graphView.contentViewContainer.WorldToLocal(context.screenMousePosition - _graphView.window.position.position);
            Node newNode = null;
            var sequenceSO = _graphView.CurrentSequence;
            if (sequenceSO == null) return false;

            switch (entry.userData)
            {
                case "line":
                    newNode = new DialogueNode(_graphView, new DialogueLine { Prompt = "New Prompt", Choices = new List<DialogueChoice>() }, sequenceSO);
                    break;
                case "choice":
                    newNode = new ChoiceNode(_graphView, new DialogueChoice { Prompt = "New Choice", FollowUpLines = new List<DialogueLine>(), SideEffects = new List<IDialogueSideEffect> ()}, sequenceSO);
                    break;
                case "aspect_cond":
                    newNode = new AspectConditionNode(_graphView, new AspectCondition(), sequenceSO);
                    break;
                case "play_cond":
                    newNode = new EventCountConditionNode(_graphView, new EventCountCondition(), sequenceSO);
                    break;
                case "side_effect":
                    newNode = new SideEffectNode(_graphView, new ChangeKingdomState(), sequenceSO);
                    break;
            }

            if (newNode != null)
            {
                newNode.SetPosition(new Rect(mousePos, Vector2.zero));
                _graphView.AddElement(newNode);

                if (_sourcePort != null)
                {
                    Port targetPort = null;
                    if (_sourcePort.direction == Direction.Output)
                        targetPort = newNode.Query<Port>().Where(p => p.direction == Direction.Input).First();
                    else
                        targetPort = newNode.Query<Port>().Where(p => p.direction == Direction.Output).First();

                    if (targetPort != null)
                    {
                        // "Insert in between" logic
                        if (_sourcePort.direction == Direction.Output)
                        {
                            var existingEdges = _sourcePort.connections.ToList();
                            Port newNodeOutput = newNode.Query<Port>().Where(p => p.direction == Direction.Output).First();
                            
                            if (newNodeOutput != null)
                            {
                                foreach (var existingEdge in existingEdges)
                                {
                                    bool shouldTransfer = !(newNode is ChoiceNode && existingEdge.input.node is ChoiceNode);

                                    if (shouldTransfer)
                                    {
                                        _graphView.RemoveElement(existingEdge);
                                        existingEdge.input.Disconnect(existingEdge);
                                        existingEdge.output.Disconnect(existingEdge);

                                        var transferEdge = new Edge { output = newNodeOutput, input = existingEdge.input };
                                        transferEdge.input.Connect(transferEdge);
                                        transferEdge.output.Connect(transferEdge);
                                        _graphView.AddElement(transferEdge);
                                    }
                                }
                            }
                        }
                        else if (_sourcePort.direction == Direction.Input)
                        {
                            var existingEdges = _sourcePort.connections.ToList();
                            Port newNodeInput = newNode.Query<Port>().Where(p => p.direction == Direction.Input).First();
                            
                            if (newNodeInput != null)
                            {
                                foreach (var existingEdge in existingEdges)
                                {
                                    bool shouldTransfer = true;
                                    if (newNode is ChoiceNode && existingEdge.output.node is ChoiceNode) shouldTransfer = false;
                                    if (newNode is SideEffectNode || newNode is ConditionNode) shouldTransfer = false;

                                    if (shouldTransfer)
                                    {
                                        _graphView.RemoveElement(existingEdge);
                                        existingEdge.input.Disconnect(existingEdge);
                                        existingEdge.output.Disconnect(existingEdge);

                                        var transferEdge = new Edge { output = existingEdge.output, input = newNodeInput };
                                        transferEdge.input.Connect(transferEdge);
                                        transferEdge.output.Connect(transferEdge);
                                        _graphView.AddElement(transferEdge);
                                    }
                                }
                            }
                        }

                        var newEdge = new Edge { output = _sourcePort.direction == Direction.Output ? _sourcePort : targetPort, input = _sourcePort.direction == Direction.Input ? _sourcePort : targetPort };
                        
                        newEdge.input.Connect(newEdge);
                        newEdge.output.Connect(newEdge);
                        _graphView.AddElement(newEdge);
                    }
                }
                
                _graphView.schedule.Execute(() => {
                    _graphView.TriggerGraphViewChanged();
                    _graphView.schedule.Execute(() => {
                        _graphView.AutoFormat();
                    });
                });
                
                return true;
            }

            return false;
        }
    }
}