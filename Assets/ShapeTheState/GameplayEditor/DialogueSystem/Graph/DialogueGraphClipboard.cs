using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class DialogueGraphClipboard
    {
        [Serializable]
        private class CopyPasteData
        {
            public List<NodeData> Nodes = new List<NodeData>();
            public List<EdgeData> Edges = new List<EdgeData>();
        }

        [Serializable]
        private class NodeData
        {
            public string Id;
            public string Type;
            public Vector2 Position;
            public string JsonData;
        }

        [Serializable]
        private class EdgeData
        {
            public string OutputNodeId;
            public string InputNodeId;
            public string OutputPortName;
            public string InputPortName;
        }

        [Serializable] private class AspectCondWrapper { public ShapeTheState.Gameplay.Kingdom.KingdomAspectSO Aspect; public ComparisonOperator Op; public int Val; }
        [Serializable] private class EventCondWrapper { public DialogueSequenceSO Seq; public ComparisonOperator Op; public int Val; }
        [Serializable] private class SideEffectWrapper { public ShapeTheState.Gameplay.Kingdom.KingdomAspectSO Aspect; public int Delta; }

        public static string SerializeGraphElements(IEnumerable<GraphElement> elements)
        {
            var data = new CopyPasteData();
            var nodeMap = new Dictionary<Node, string>();

            foreach (var element in elements)
            {
                if (element is BaseNode bn && !(bn is SequenceNode))
                {
                    var id = Guid.NewGuid().ToString();
                    nodeMap[bn] = id;

                    var nd = new NodeData { Id = id, Position = bn.GetPosition().position };
                    if (bn is DialogueNode dn)
                    {
                        var clone = new DialogueLine { Prompt = dn.Data.Prompt };
                        nd.Type = "Dialogue"; nd.JsonData = JsonUtility.ToJson(clone);
                    }
                    else if (bn is ChoiceNode cn)
                    {
                        var clone = new DialogueChoice { Prompt = cn.Data.Prompt };
                        nd.Type = "Choice"; nd.JsonData = JsonUtility.ToJson(clone);
                    }
                    else if (bn is AspectConditionNode ac)
                    {
                        var wrapper = new AspectCondWrapper { Aspect = ac.Data.Aspect, Op = ac.Data.ComparisonOperator, Val = ac.Data.Value };
                        nd.Type = "AspectCond"; nd.JsonData = JsonUtility.ToJson(wrapper);
                    }
                    else if (bn is EventCountConditionNode ec)
                    {
                        var wrapper = new EventCondWrapper { Seq = ec.Data.Sequence, Op = ec.Data.ComparisonOperator, Val = ec.Data.Count };
                        nd.Type = "EventCond"; nd.JsonData = JsonUtility.ToJson(wrapper);
                    }
                    else if (bn is SideEffectNode seNode)
                    {
                        var wrapper = new SideEffectWrapper { Aspect = seNode.Data.Aspect, Delta = seNode.Data.Delta };
                        nd.Type = "SideEffect"; nd.JsonData = JsonUtility.ToJson(wrapper);
                    }
                    data.Nodes.Add(nd);
                }
            }

            foreach (var element in elements)
            {
                if (element is Edge edge)
                {
                    if (edge.output.node != null && edge.input.node != null && 
                        nodeMap.TryGetValue(edge.output.node, out var outId) && 
                        nodeMap.TryGetValue(edge.input.node, out var inId))
                    {
                        data.Edges.Add(new EdgeData { 
                            OutputNodeId = outId, 
                            InputNodeId = inId,
                            OutputPortName = edge.output.portName ?? "",
                            InputPortName = edge.input.portName ?? ""
                        });
                    }
                }
            }

            return JsonUtility.ToJson(data);
        }

        public static bool CanPasteSerializedData(string data)
        {
            try { return JsonUtility.FromJson<CopyPasteData>(data).Nodes.Count > 0; }
            catch { return false; }
        }

        public static void UnserializeAndPaste(DialogueGraphView graphView, string data)
        {
            var pasteData = JsonUtility.FromJson<CopyPasteData>(data);
            if (pasteData == null || pasteData.Nodes == null) return;

            graphView.ClearSelection();
            var sequenceSO = graphView.CurrentSequence;
            var createdNodes = new Dictionary<string, Node>();

            foreach (var nodeData in pasteData.Nodes)
            {
                BaseNode newNode = null;
                if (nodeData.Type == "Dialogue")
                {
                    var line = JsonUtility.FromJson<DialogueLine>(nodeData.JsonData) ?? new DialogueLine();
                    line.Choices = new List<DialogueChoice>();
                    newNode = new DialogueNode(graphView, line, sequenceSO);
                }
                else if (nodeData.Type == "Choice")
                {
                    var choice = JsonUtility.FromJson<DialogueChoice>(nodeData.JsonData) ?? new DialogueChoice();
                    choice.FollowUpLines = new List<DialogueLine>();
                    choice.SideEffects = new List<IDialogueSideEffect>();
                    newNode = new ChoiceNode(graphView, choice, sequenceSO);
                }
                else if (nodeData.Type == "AspectCond")
                {
                    var w = JsonUtility.FromJson<AspectCondWrapper>(nodeData.JsonData);
                    newNode = new AspectConditionNode(graphView, new AspectCondition { Aspect = w.Aspect, ComparisonOperator = w.Op, Value = w.Val }, sequenceSO);
                }
                else if (nodeData.Type == "EventCond")
                {
                    var w = JsonUtility.FromJson<EventCondWrapper>(nodeData.JsonData);
                    newNode = new EventCountConditionNode(graphView, new EventCountCondition { Sequence = w.Seq, ComparisonOperator = w.Op, Count = w.Val }, sequenceSO);
                }
                else if (nodeData.Type == "SideEffect")
                {
                    var w = JsonUtility.FromJson<SideEffectWrapper>(nodeData.JsonData);
                    newNode = new SideEffectNode(graphView, new ChangeKingdomState { Aspect = w.Aspect, Delta = w.Delta }, sequenceSO);
                }

                if (newNode != null)
                {
                    newNode.SetPosition(new Rect(nodeData.Position + new Vector2(50, 50), Vector2.zero));
                    graphView.AddElement(newNode);
                    graphView.AddToSelection(newNode);
                    createdNodes[nodeData.Id] = newNode;
                }
            }

            foreach (var edgeData in pasteData.Edges)
            {
                if (createdNodes.TryGetValue(edgeData.OutputNodeId, out var outNode) && 
                    createdNodes.TryGetValue(edgeData.InputNodeId, out var inNode))
                {
                    var outPort = outNode.Query<Port>().Where(p => p.direction == Direction.Output && (p.portName ?? "") == edgeData.OutputPortName).First();
                    var inPort = inNode.Query<Port>().Where(p => p.direction == Direction.Input && (p.portName ?? "") == edgeData.InputPortName).First();
                    
                    if (outPort != null && inPort != null)
                    {
                        var edge = new Edge { output = outPort, input = inPort };
                        edge.input.Connect(edge);
                        edge.output.Connect(edge);
                        graphView.AddElement(edge);
                    }
                }
            }
        }
    }
}