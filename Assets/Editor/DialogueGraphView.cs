using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Kingdom;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.Editor
{
    public class DialogueEdgeConnectorListener : IEdgeConnectorListener
    {
        private DialogueGraphView _graphView;
        public DialogueEdgeConnectorListener(DialogueGraphView graphView) => _graphView = graphView;

        public void OnDropOutsidePort(Edge edge, Vector2 position)
        {
            _graphView.OpenSearchWindow(position, edge.output ?? edge.input);
        }

        public void OnDrop(GraphView graphView, Edge edge)
        {
            var edgesToCreate = new List<Edge> { edge };
            var change = new GraphViewChange { edgesToCreate = edgesToCreate };
            
            // Unity's GraphView automatically handles visual edge creation internally 
            // when dropping a dragged edge onto a port if it's compatible.
            // We just need to trigger the logic that updates our SO, but we don't
            // need to manually add the edge to the graph view as that causes duplicates.

            if (graphView.graphViewChanged != null)
            {
                graphView.graphViewChanged(change);
            }
            
            // Autoformat explicitly on connection
            if (graphView is DialogueGraphView dgv)
            {
                dgv.schedule.Execute(() => dgv.AutoFormat());
            }
        }
    }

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

            if (_sourcePort == null)
            {
                tree.Add(new SearchTreeEntry(new GUIContent("New Sequence")) { level = 1, userData = "new_sequence" });
                tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Line")) { level = 1, userData = "line" });
                tree.Add(new SearchTreeEntry(new GUIContent("Choice")) { level = 1, userData = "choice" });
                
                tree.Add(new SearchTreeGroupEntry(new GUIContent("Conditions"), 1));
                tree.Add(new SearchTreeEntry(new GUIContent("Aspect Check")) { level = 2, userData = "aspect_cond" });
                tree.Add(new SearchTreeEntry(new GUIContent("Play Count")) { level = 2, userData = "play_cond" });

                tree.Add(new SearchTreeGroupEntry(new GUIContent("Side Effects"), 1));
                tree.Add(new SearchTreeEntry(new GUIContent("Kingdom State Change")) { level = 2, userData = "side_effect" });
            }
            else
            {
                Node sourceNode = _sourcePort.node;
                if (_sourcePort.direction == Direction.Output)
                {
                    if (sourceNode is DialogueNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Line")) { level = 1, userData = "line" });
                        tree.Add(new SearchTreeEntry(new GUIContent("Choice")) { level = 1, userData = "choice" });
                    }
                    else if (sourceNode is SequenceNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Line")) { level = 1, userData = "line" });
                    }
                    else if (sourceNode is ChoiceNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Line")) { level = 1, userData = "line" });
                    }
                    else if (sourceNode is ConditionNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Sequence Root")) { level = 1, userData = "sequence" });
                    }
                    else if (sourceNode is SideEffectNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Choice")) { level = 1, userData = "choice" });
                    }
                }
                else // Input port (dragging from an input to the void)
                {
                    if (sourceNode is ChoiceNode cn && _sourcePort == cn.SideEffectPort)
                    {
                        tree.Add(new SearchTreeGroupEntry(new GUIContent("Side Effects"), 1));
                        tree.Add(new SearchTreeEntry(new GUIContent("Kingdom State Change")) { level = 2, userData = "side_effect" });
                    }
                    else if (sourceNode is ChoiceNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Line")) { level = 1, userData = "line" });
                    }
                    else if (sourceNode is DialogueNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Choice")) { level = 1, userData = "choice" });
                    }
                    else if (sourceNode is SequenceNode sn && _sourcePort == sn.ConditionPort)
                    {
                        tree.Add(new SearchTreeGroupEntry(new GUIContent("Conditions"), 1));
                        tree.Add(new SearchTreeEntry(new GUIContent("Aspect Check")) { level = 2, userData = "aspect_cond" });
                        tree.Add(new SearchTreeEntry(new GUIContent("Play Count")) { level = 2, userData = "play_cond" });
                    }
                    else if (sourceNode is SequenceNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Choice")) { level = 1, userData = "choice" });
                    }
                }
            }

            return tree;
        }

        public bool OnSelectEntry(SearchTreeEntry entry, SearchWindowContext context)
        {
            Vector2 mousePos = _graphView.contentViewContainer.WorldToLocal(context.screenMousePosition - _graphView.window.position.position);
            Node newNode = null;

            switch (entry.userData)
            {
                case "new_sequence":
                    _graphView.CreateNewSequenceAsset();
                    return true;
                case "line":
                    var line = new DialogueLine { Prompt = "New Prompt", Choices = new List<DialogueChoice>() };
                    newNode = new DialogueNode(_graphView, line, null);
                    break;
                case "choice":
                    var choice = new DialogueChoice { Prompt = "New Choice", FollowUpLines = new List<DialogueLine>(), SideEffects = new List<IDialogueSideEffect> ()};
                    newNode = new ChoiceNode(_graphView, choice, null);
                    break;
                case "aspect_cond":
                    newNode = new ConditionNode(_graphView, new AspectCondition(), null);
                    break;
                case "play_cond":
                    newNode = new ConditionNode(_graphView, new EventCountCondition(), null);
                    break;
                case "side_effect":
                    newNode = new SideEffectNode(_graphView, new ChangeKingdomState(), null);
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
                        
                        // We ONLY connect it to ports and add to graph, we don't manually invoke graphViewChanged. 
                        // It will trigger when elements are added/removed internally or when we force sync.
                        newEdge.input.Connect(newEdge);
                        newEdge.output.Connect(newEdge);
                        _graphView.AddElement(newEdge);
                    }
                }
                
                // Force sync and autoformat after search window modifications
                _graphView.schedule.Execute(() => {
                    if (_graphView.graphViewChanged != null)
                    {
                        _graphView.graphViewChanged(new GraphViewChange());
                    }

                    _graphView.schedule.Execute(() => {
                        _graphView.AutoFormat();
                    });
                });
                
                return true;
            }

            return false;
        }
    }

    public class DialogueGraphView : GraphView
    {
        public System.Action OnRequestRefresh;
        public EditorWindow window;
        private DialogueSearchWindow _searchWindow;
        private Dictionary<DialogueSequenceSO, SequenceNode> _sequenceNodeMap = new();

        public DialogueGraphView(EditorWindow editorWindow)
        {
            window = editorWindow;
            
            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Editor/DialogueGraph.uss");
            if (styleSheet != null) styleSheets.Add(styleSheet);
            AddToClassList("dialogue-graph");
            
            Insert(0, new GridBackground());

            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());
            this.AddManipulator(new ContentZoomer());

            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);

            graphViewChanged = OnGraphViewChanged;

            _searchWindow = ScriptableObject.CreateInstance<DialogueSearchWindow>();

            serializeGraphElements = SerializeGraphElementsImpl;
            canPasteSerializedData = CanPasteSerializedDataImpl;
            unserializeAndPaste = UnserializeAndPasteImpl;
        }

        [Serializable]
        private class CopyPasteData
        {
            public List<NodeData> Nodes = new List<NodeData>();
        }

        [Serializable]
        private class NodeData
        {
            public string Type;
            public Vector2 Position;
            public string JsonData;
        }

        [Serializable]
        private class AspectCondWrapper { public KingdomAspectSO Aspect; public ComparisonOperator Op; public int Val; }
        [Serializable]
        private class EventCondWrapper { public DialogueSequenceSO Seq; public ComparisonOperator Op; public int Val; }
        [Serializable]
        private class SideEffectWrapper { public KingdomAspectSO Aspect; public int Delta; }

        private string SerializeGraphElementsImpl(IEnumerable<GraphElement> elements)
        {
            var data = new CopyPasteData();
            foreach (var element in elements)
            {
                if (element is DialogueNode dn)
                {
                    var clone = new DialogueLine { Prompt = dn.Data.Prompt };
                    data.Nodes.Add(new NodeData { Type = "Dialogue", Position = dn.GetPosition().position, JsonData = JsonUtility.ToJson(clone) });
                }
                else if (element is ChoiceNode cn)
                {
                    var clone = new DialogueChoice { Prompt = cn.Data.Prompt };
                    data.Nodes.Add(new NodeData { Type = "Choice", Position = cn.GetPosition().position, JsonData = JsonUtility.ToJson(clone) });
                }
                else if (element is ConditionNode condNode)
                {
                    if (condNode.Data is AspectCondition ac)
                    {
                        var wrapper = new AspectCondWrapper { Aspect = ac.Aspect, Op = ac.ComparisonOperator, Val = ac.Value };
                        data.Nodes.Add(new NodeData { Type = "AspectCond", Position = condNode.GetPosition().position, JsonData = JsonUtility.ToJson(wrapper) });
                    }
                    else if (condNode.Data is EventCountCondition ec)
                    {
                        var wrapper = new EventCondWrapper { Seq = ec.Sequence, Op = ec.ComparisonOperator, Val = ec.Count };
                        data.Nodes.Add(new NodeData { Type = "EventCond", Position = condNode.GetPosition().position, JsonData = JsonUtility.ToJson(wrapper) });
                    }
                }
                else if (element is SideEffectNode seNode)
                {
                    var wrapper = new SideEffectWrapper { Aspect = seNode.Data.Aspect, Delta = seNode.Data.Delta };
                    data.Nodes.Add(new NodeData { Type = "SideEffect", Position = seNode.GetPosition().position, JsonData = JsonUtility.ToJson(wrapper) });
                }
            }
            return JsonUtility.ToJson(data);
        }

        private bool CanPasteSerializedDataImpl(string data)
        {
            try
            {
                return JsonUtility.FromJson<CopyPasteData>(data).Nodes.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        private void UnserializeAndPasteImpl(string operationName, string data)
        {
            var pasteData = JsonUtility.FromJson<CopyPasteData>(data);
            if (pasteData == null || pasteData.Nodes == null) return;

            ClearSelection();

            foreach (var nodeData in pasteData.Nodes)
            {
                Node newNode = null;
                if (nodeData.Type == "Dialogue")
                {
                    var line = JsonUtility.FromJson<DialogueLine>(nodeData.JsonData) ?? new DialogueLine();
                    line.Choices = new List<DialogueChoice>();
                    newNode = new DialogueNode(this, line, null);
                }
                else if (nodeData.Type == "Choice")
                {
                    var choice = JsonUtility.FromJson<DialogueChoice>(nodeData.JsonData) ?? new DialogueChoice();
                    choice.FollowUpLines = new List<DialogueLine>();
                    choice.SideEffects = new List<IDialogueSideEffect>();
                    newNode = new ChoiceNode(this, choice, null);
                }
                else if (nodeData.Type == "AspectCond")
                {
                    var w = JsonUtility.FromJson<AspectCondWrapper>(nodeData.JsonData);
                    newNode = new ConditionNode(this, new AspectCondition { Aspect = w.Aspect, ComparisonOperator = w.Op, Value = w.Val }, null);
                }
                else if (nodeData.Type == "EventCond")
                {
                    var w = JsonUtility.FromJson<EventCondWrapper>(nodeData.JsonData);
                    newNode = new ConditionNode(this, new EventCountCondition { Sequence = w.Seq, ComparisonOperator = w.Op, Count = w.Val }, null);
                }
                else if (nodeData.Type == "SideEffect")
                {
                    var w = JsonUtility.FromJson<SideEffectWrapper>(nodeData.JsonData);
                    newNode = new SideEffectNode(this, new ChangeKingdomState { Aspect = w.Aspect, Delta = w.Delta }, null);
                }

                if (newNode != null)
                {
                    newNode.SetPosition(new Rect(nodeData.Position + new Vector2(50, 50), Vector2.zero));
                    AddElement(newNode);
                    AddToSelection(newNode);
                }
            }
        }

        public void ValidateAllNodes()
        {
            foreach (var kvp in _sequenceNodeMap)
            {
                ValidateNodes(kvp.Key, kvp.Value);
            }
        }

        private void ValidateNodes(DialogueSequenceSO owner, SequenceNode seqNode)
        {
            if (owner == null || seqNode == null) return;
            var so = new SerializedObject(owner);

            var soLogs = new List<ArtificeToolkit.Editor.Artifice_Validator.ValidatorLog>();
            var prop = so.GetIterator();
            if (prop.NextVisible(true)) {
                do {
                    if (prop.name == "Lines" || prop.name == "Conditions") {
                        ArtificeToolkit.Editor.Artifice_ValidatorExtensions.GenerateValidatorLogs(prop, soLogs, GetType());
                        continue;
                    }
                    GetValidationErrorsRecursive(prop, soLogs);
                } while (prop.NextVisible(false));
            }
            seqNode.SetValidationErrors(soLogs);

            var conditionEdges = seqNode.ConditionPort.connections.ToList();
            var conditionsProp = so.FindProperty("Conditions");
            if (conditionsProp != null)
            {
                for (int i = 0; i < conditionEdges.Count; i++)
                {
                    if (i < conditionsProp.arraySize && conditionEdges[i].output.node is ConditionNode cNode)
                    {
                        ValidateNode(cNode, conditionsProp.GetArrayElementAtIndex(i));
                    }
                }
            }

            var edges = seqNode.OutputPort.connections.ToList();
            if (edges.Count > 0 && edges[0].input.node is DialogueNode firstNode)
            {
                var linesProp = so.FindProperty("Lines");
                if (linesProp != null)
                {
                    TraverseAndValidate(firstNode, linesProp, 0);
                }
            }
        }

        private int TraverseAndValidate(DialogueNode node, SerializedProperty listProp, int index)
        {
            if (index >= listProp.arraySize) return index;
            
            var elementProp = listProp.GetArrayElementAtIndex(index);
            ValidateNode(node, elementProp);

            var choicesProp = elementProp.FindPropertyRelative("Choices");
            
            var edges = node.OutputPort.connections.ToList();
            edges.Sort((a, b) => a.input.node.GetPosition().y.CompareTo(b.input.node.GetPosition().y));
            
            bool hasFollowUpDialogue = false;
            foreach (var edge in edges)
            {
                if (edge.input.node is DialogueNode nextDialogue)
                {
                    index = TraverseAndValidate(nextDialogue, listProp, index + 1);
                    hasFollowUpDialogue = true;
                }
            }

            if (!hasFollowUpDialogue && choicesProp != null)
            {
                int choiceIndex = 0;
                foreach (var edge in edges)
                {
                    if (edge.input.node is ChoiceNode choiceNode)
                    {
                        if (choiceIndex < choicesProp.arraySize)
                        {
                            var choiceProp = choicesProp.GetArrayElementAtIndex(choiceIndex);
                            ValidateNode(choiceNode, choiceProp);

                            var sideEffectsProp = choiceProp.FindPropertyRelative("SideEffects");
                            var seEdges = choiceNode.SideEffectPort.connections.ToList();
                            seEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
                            
                            if (sideEffectsProp != null)
                            {
                                for (int seIndex = 0; seIndex < seEdges.Count; seIndex++)
                                {
                                    if (seIndex < sideEffectsProp.arraySize && seEdges[seIndex].output.node is SideEffectNode seNode)
                                    {
                                        ValidateNode(seNode, sideEffectsProp.GetArrayElementAtIndex(seIndex));
                                    }
                                }
                            }

                            var followUpsProp = choiceProp.FindPropertyRelative("FollowUpLines");
                            var choiceEdges = choiceNode.OutputPort.connections.ToList();
                            if (choiceEdges.Count > 0 && choiceEdges[0].input.node is DialogueNode choiceNextNode && followUpsProp != null)
                            {
                                TraverseAndValidate(choiceNextNode, followUpsProp, 0);
                            }
                        }
                        choiceIndex++;
                    }
                }
            }

            return index;
        }

        private void ValidateNode(BaseNode node, SerializedProperty property)
        {
            var logs = new List<ArtificeToolkit.Editor.Artifice_Validator.ValidatorLog>();
            GetValidationErrorsRecursive(property, logs);
            node.SetValidationErrors(logs);
        }

        private void GetValidationErrorsRecursive(SerializedProperty property, List<ArtificeToolkit.Editor.Artifice_Validator.ValidatorLog> logs)
        {
            if (property == null) return;
            
            ArtificeToolkit.Editor.Artifice_ValidatorExtensions.GenerateValidatorLogs(property, logs, GetType());

            if (property.propertyType != SerializedPropertyType.Generic && property.propertyType != SerializedPropertyType.ManagedReference) return;

            var endProp = property.GetEndProperty();
            var childProp = property.Copy();
            if (childProp.NextVisible(true))
            {
                do
                {
                    if (SerializedProperty.EqualContents(childProp, endProp)) break;
                    
                    if (childProp.name == "Choices" || childProp.name == "FollowUpLines" || childProp.name == "SideEffects" || childProp.name == "Conditions" || childProp.name == "Lines")
                    {
                        ArtificeToolkit.Editor.Artifice_ValidatorExtensions.GenerateValidatorLogs(childProp, logs, GetType());
                        continue; 
                    }
                    
                    GetValidationErrorsRecursive(childProp, logs);
                } while (childProp.NextVisible(false));
            }
        }

        public void AutoFormat()
        {
            float currentY = 0;
            foreach (var kvp in _sequenceNodeMap)
            {
                var seqNode = kvp.Value;
                
                seqNode.SetPosition(new Rect(new Vector2(0, currentY), Vector2.zero));
                
                var conditionEdges = seqNode.ConditionPort.connections.ToList();
                if (conditionEdges.Count > 0)
                {
                    float condHeight = conditionEdges.Count * 120;
                    float condY = currentY - (condHeight / 2f) + 60;
                    foreach (var edge in conditionEdges)
                    {
                        if (edge.output.node is ConditionNode condNode)
                        {
                            condNode.SetPosition(new Rect(new Vector2(-500, condY), Vector2.zero));
                            condY += 120;
                        }
                    }
                }
                
                var edges = seqNode.OutputPort.connections.ToList();
                if (edges.Count > 0 && edges[0].input.node is DialogueNode firstNode)
                {
                    float sequenceHeight = FormatNodes(firstNode, new Vector2(400, currentY));
                    currentY += sequenceHeight + 350;
                }
                else
                {
                    currentY += 150 + 350;
                }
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
                        
                        float childY = currentPos.y - (subtreeHeight / 2f) + 100;
                        
                        foreach (var choiceNode in choices)
                        {
                            float xOffset = 0;
                            var seEdges = choiceNode.SideEffectPort.connections.ToList();
                            seEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
                            
                            if (seEdges.Count > 0)
                            {
                                float seStepY = 80;
                                float seEstimatedHeight = 60;
                                float seTotalHeight = (seEdges.Count - 1) * seStepY + seEstimatedHeight;
                                float choiceNodeEstimatedHeight = 80;
                                float seY = childY + (choiceNodeEstimatedHeight / 2f) - (seTotalHeight / 2f);
                                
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
                            choiceNode.SetPosition(new Rect(new Vector2(choiceX, childY), Vector2.zero));
                            
                            var choiceNextEdges = choiceNode.OutputPort.connections.ToList();
                            if (choiceNextEdges.Count > 0 && choiceNextEdges[0].input.node is DialogueNode choiceNextNode)
                            {
                                float followUpX = choiceX + 450;
                                float h = FormatNodes(choiceNextNode, new Vector2(followUpX, childY));
                                childY += h + 120;
                            }
                            else
                            {
                                childY += 150 + 120; 
                            }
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

        public void Populate(IEnumerable<DialogueSequenceSO> sequences)
        {
            graphViewChanged = null; // Disable event to avoid modifying assets while clearing the graph
            DeleteElements(graphElements);
            _sequenceNodeMap.Clear();

            float currentY = 0;
            foreach (var seq in sequences)
            {
                if (seq == null) continue;

                var seqNode = new SequenceNode(this, seq);
                seqNode.SetPosition(new Rect(new Vector2(0, currentY), Vector2.zero));
                AddElement(seqNode);
                _sequenceNodeMap[seq] = seqNode;

                if (seq.Conditions != null)
                {
                    float condHeight = seq.Conditions.Count * 120;
                    float condY = currentY - (condHeight / 2f) + 60;
                    foreach (var cond in seq.Conditions)
                    {
                        var condNode = new ConditionNode(this, cond, seq);
                        condNode.SetPosition(new Rect(new Vector2(-500, condY), Vector2.zero));
                        AddElement(condNode);
                        Connect(condNode.OutputPort, seqNode.ConditionPort);
                        condY += 120;
                    }
                }

                float sequenceHeight = DrawLines(seq.Lines, seq, seqNode, seqNode.OutputPort, new Vector2(400, currentY));
                currentY += sequenceHeight + 350;
            }
            
            graphViewChanged = OnGraphViewChanged; // Re-enable event after population
            ValidateAllNodes();
        }

        public void FocusSequence(DialogueSequenceSO seq)
        {
            if (!_sequenceNodeMap.TryGetValue(seq, out var rootNode)) return;

            var sequenceNodes = GetNodesInSequence(rootNode);
            if (sequenceNodes.Count == 0) return;

            ClearSelection();
            foreach (var n in sequenceNodes) AddToSelection(n);

            // Calculate bounding box
            Rect rect = sequenceNodes[0].layout;
            foreach (var n in sequenceNodes.Skip(1))
            {
                var layout = n.layout;
                rect.xMin = Mathf.Min(rect.xMin, layout.xMin);
                rect.yMin = Mathf.Min(rect.yMin, layout.yMin);
                rect.xMax = Mathf.Max(rect.xMax, layout.xMax);
                rect.yMax = Mathf.Max(rect.yMax, layout.yMax);
            }

            // Margin
            rect.xMin -= 50;
            rect.yMin -= 50;
            rect.xMax += 50;
            rect.yMax += 50;

            // Instant for now, we'll try to animate if possible
            CalculateFrameAndAnimate(rect);
        }

        private void CalculateFrameAndAnimate(Rect rect)
        {
            // Unity's GraphView doesn't have a simple "FrameRect" that is smooth.
            // We'll use a simple approximation.
            float windowWidth = layout.width;
            float windowHeight = layout.height;
            if (windowWidth <= 0 || windowHeight <= 0)
            {
                FrameSelection();
                return;
            }

            float scaleX = windowWidth / rect.width;
            float scaleY = windowHeight / rect.height;
            float targetScale = Mathf.Min(scaleX, scaleY);
            targetScale = Mathf.Clamp(targetScale, minScale, maxScale);

            Vector3 targetPosition = new Vector3(-rect.center.x * targetScale + windowWidth / 2, -rect.center.y * targetScale + windowHeight / 2, 0);

            // Animate
            var startPos = (Vector3)contentViewContainer.resolvedStyle.translate;
            var startScale = contentViewContainer.resolvedStyle.scale.value;
            var targetScaleVec = new Vector3(targetScale, targetScale, 1);

            var startTimestamp = EditorApplication.timeSinceStartup;
            const float duration = 0.3f;

            this.schedule.Execute(() => {
                float t = (float)(EditorApplication.timeSinceStartup - startTimestamp) / duration;
                if (t > 1) t = 1;

                // Smoothstep
                float st = t * t * (3 - 2 * t);
                
                var lerpedPos = Vector3.Lerp(startPos, targetPosition, st);
                var lerpedScale = Vector3.Lerp(startScale, targetScaleVec, st);
                
                contentViewContainer.style.translate = new Translate(lerpedPos.x, lerpedPos.y, lerpedPos.z);
                contentViewContainer.style.scale = new Scale(lerpedScale);

                if (t >= 1) return;
            }).Until(() => EditorApplication.timeSinceStartup - startTimestamp >= duration);
        }

        private List<Node> GetNodesInSequence(SequenceNode root)
        {
            var nodes = new List<Node>();
            var visited = new HashSet<Node>();
            var queue = new Queue<Node>();
            queue.Enqueue(root);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (visited.Contains(current)) continue;
                visited.Add(current);
                nodes.Add(current);

                // Get nodes connected to outputs
                foreach (var port in current.Query<Port>().Where(p => p.direction == Direction.Output).ToList())
                {
                    foreach (var edge in port.connections)
                    {
                        queue.Enqueue(edge.input.node);
                    }
                }
                
                // Also get conditions connected to sequence root
                if (current is SequenceNode sn)
                {
                    foreach (var edge in sn.ConditionPort.connections)
                    {
                        queue.Enqueue(edge.output.node);
                    }
                }
            }
            return nodes;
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

        private float DrawLines(List<DialogueLine> lines, DialogueSequenceSO owner, Node parentNode, Port parentPort, Vector2 pos)
        {
            if (lines == null || lines.Count == 0) return 150;

            float totalHeight = 0;
            Node previousNode = parentNode;
            Port previousPort = parentPort;
            Vector2 currentPos = pos;

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var node = new DialogueNode(this, line, owner);
                node.SetPosition(new Rect(currentPos, Vector2.zero));
                AddElement(node);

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
                        var choiceNode = new ChoiceNode(this, choice, owner);
                        
                        float xOffset = 0;
                        if (choice.SideEffects != null && choice.SideEffects.Count > 0)
                        {
                            // Improved Side Effect Node spacing and center alignment
                            float seStepY = 80;
                            float seEstimatedHeight = 60;
                            float seTotalHeight = (choice.SideEffects.Count - 1) * seStepY + seEstimatedHeight;
                            float choiceNodeEstimatedHeight = 80;
                            float seY = childY + (choiceNodeEstimatedHeight / 2f) - (seTotalHeight / 2f);

                            foreach (var se in choice.SideEffects)
                            {
                                var seNode = new SideEffectNode(this, se, owner);
                                seNode.SetPosition(new Rect(new Vector2(currentPos.x + 550, seY), Vector2.zero));
                                AddElement(seNode);
                                Connect(seNode.OutputPort, choiceNode.SideEffectPort);
                                seY += seStepY;
                            }
                            xOffset = 380;
                        }

                        float choiceX = currentPos.x + 550 + xOffset;
                        choiceNode.SetPosition(new Rect(new Vector2(choiceX, childY), Vector2.zero));
                        AddElement(choiceNode);
                        
                        // Default Edge for now to ensure it works, we'll style it later
                        var edge = new Edge { output = choicesPort, input = choiceNode.InputPort };
                        edge.input.Connect(edge);
                        edge.output.Connect(edge);
                        AddElement(edge);

                        List<DialogueLine> nextLines = choice.FollowUpLines != null && choice.FollowUpLines.Count > 0 
                            ? choice.FollowUpLines 
                            : null;

                        float followUpX = choiceX + 450;
                        float h = DrawLines(nextLines, owner, choiceNode, choiceNode.OutputPort, new Vector2(followUpX, childY));
                        childY += h + 120;
                    }

                    totalHeight = Mathf.Max(totalHeight, subtreeHeight);
                    return totalHeight;
                }
                else if (i + 1 < lines.Count)
                {
                    previousNode = node;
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
            var edge = new Edge { output = output, input = input };
            edge.input.Connect(edge);
            edge.output.Connect(edge);
            AddElement(edge);
        }

        private GraphViewChange OnGraphViewChanged(GraphViewChange change)
        {
            if (change.elementsToRemove != null)
            {
                var edgesToRemove = new List<Edge>();
                foreach (var element in change.elementsToRemove)
                {
                    if (element is Edge edge)
                    {
                        edgesToRemove.Add(edge);
                    }
                    else if (element is Node node)
                    {
                        foreach (var port in node.Query<Port>().ToList())
                        {
                            foreach (var connectedEdge in port.connections)
                            {
                                edgesToRemove.Add(connectedEdge);
                            }
                        }
                    }
                }

                foreach (var edge in edgesToRemove)
                {
                    if (!change.elementsToRemove.Contains(edge))
                    {
                        change.elementsToRemove.Add(edge);
                    }
                }
            }

            this.schedule.Execute(SyncAllSOs);

            return change;
        }

        private void SyncAllSOs()
        {
            if (window is DialogueSequencesWindow seqWindow)
            {
                seqWindow.IgnoreRefreshes(0.5f);
            }
            
            foreach (var kvp in _sequenceNodeMap)
            {
                SyncSOFromGraph(kvp.Key, kvp.Value);
            }
            
            ValidateAllNodes();
        }

        private void SyncSOFromGraph(DialogueSequenceSO owner, SequenceNode seqNode)
        {
            if (owner == null || seqNode == null) return;
            
            Undo.RecordObject(owner, "Update Sequence Graph");

            // Rebuild conditions
            owner.Conditions.Clear();
            foreach (var edge in seqNode.ConditionPort.connections)
            {
                if (edge.output.node is ConditionNode condNode)
                {
                    owner.Conditions.Add(condNode.Data);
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

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            OpenSearchWindow(evt.mousePosition, null);
        }

        public void OpenSearchWindow(Vector2 mousePosition, Port sourcePort)
        {
            _searchWindow.Init(this, sourcePort);
            // SearchWindow.Open needs screen position.
            // mousePosition from BuildContextualMenu is relative to the window.
            // mousePosition from OnDropOutsidePort is relative to the GraphView.
            
            // We use the panel space to get the screen position reliably.
            var screenPos = GUIUtility.GUIToScreenPoint(mousePosition);
            
            // Passing 0,0 width/height sometimes causes centering. 
            // We'll pass some values to help Unity place it correctly.
            SearchWindow.Open(new SearchWindowContext(screenPos, 240, 320), _searchWindow);
        }

        public void CreateNewSequenceAsset()
        {
            var seq = ScriptableObject.CreateInstance<DialogueSequenceSO>();
            string folder = "Assets/_ShapeTheStateAssets/Dialogue/Sequences";
            if (!AssetDatabase.IsValidFolder(folder)) {
                folder = "Assets";
            }
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/New Sequence.asset");
            AssetDatabase.CreateAsset(seq, path);
            AssetDatabase.SaveAssets();
            OnRequestRefresh?.Invoke();
            
            this.schedule.Execute(() => {
                FocusSequence(seq);
            }).StartingIn(600);
        }

        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            return ports.Where(p => {
                if (p.direction == startPort.direction || p.node == startPort.node) return false;
                
                // Prevent Cycles: An input port should not connect to an ancestor's output port
                if (IsAncestor(p.node, startPort.node)) return false;
                if (IsAncestor(startPort.node, p.node)) return false;

                var outputPort = startPort.direction == Direction.Output ? startPort : p;
                var inputPort = startPort.direction == Direction.Input ? startPort : p;

                // Rule: SequenceNode -> DialogueNode (Single)
                if (outputPort.node is SequenceNode sn && inputPort.node is DialogueNode)
                {
                    if (outputPort.connections.Any()) return false;
                    return true;
                }

                // Rule: DialogueNode -> ChoiceNode (Multi) OR DialogueNode -> DialogueNode (Single)
                if (outputPort.node is DialogueNode dn)
                {
                    if (inputPort.node is ChoiceNode cn && inputPort == cn.InputPort)
                    {
                        if (outputPort.connections.Any(c => c.input.node is DialogueNode)) return false;
                        return true;
                    }
                    if (inputPort.node is DialogueNode)
                    {
                        if (outputPort.connections.Any()) return false;
                        return true;
                    }
                }

                // Rule: ChoiceNode -> DialogueNode (Single)
                if (outputPort.node is ChoiceNode cn2 && inputPort.node is DialogueNode)
                {
                    if (outputPort.connections.Any()) return false;
                    return true;
                }

                // Rule: SideEffectNode -> ChoiceNode (SideEffectPort, Multi)
                if (outputPort.node is SideEffectNode && inputPort.node is ChoiceNode cn3 && inputPort == cn3.SideEffectPort)
                {
                    return true;
                }

                // Rule: ConditionNode -> SequenceNode (ConditionPort, Multi)
                if (outputPort.node is ConditionNode && inputPort.node is SequenceNode sn2 && inputPort == sn2.ConditionPort)
                {
                    return true;
                }
                
                return false;
            }).ToList();
        }

        private bool IsAncestor(Node potentialAncestor, Node node)
        {
            var visited = new HashSet<Node>();
            var queue = new Queue<Node>();
            queue.Enqueue(node);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current == potentialAncestor) return true;
                if (visited.Contains(current)) continue;
                visited.Add(current);

                // Get nodes connected to inputs (parents)
                foreach (var port in current.Query<Port>().Where(p => p.direction == Direction.Input).ToList())
                {
                    foreach (var edge in port.connections)
                    {
                        queue.Enqueue(edge.output.node);
                    }
                }
            }
            return false;
        }
    }

    public abstract class BaseNode : Node
    {
        public DialogueSequenceSO Owner;
        protected DialogueGraphView GraphView;
        protected BaseNode(DialogueGraphView graphView, string headerTitle)
        {
            GraphView = graphView;
            title = headerTitle;
            AddToClassList("base-node");
            
            RegisterCallback<PointerDownEvent>(evt => {
                if (evt.clickCount == 2 && Owner != null)
                {
                    Selection.activeObject = Owner;
                    EditorGUIUtility.PingObject(Owner);
                    EditorUtility.FocusProjectWindow();
                    evt.StopPropagation();
                }
            });
        }

        public void SetValidationErrors(List<ArtificeToolkit.Editor.Artifice_Validator.ValidatorLog> logs)
        {
            var errorBanner = mainContainer.Q<VisualElement>("validation-error-banner");
            if (logs != null && logs.Count > 0)
            {
                if (errorBanner == null)
                {
                    errorBanner = new VisualElement { name = "validation-error-banner" };
                    errorBanner.style.flexDirection = FlexDirection.Row;
                    errorBanner.style.backgroundColor = new Color(0.3f, 0.1f, 0.1f, 0.8f);
                    errorBanner.style.paddingLeft = 5;
                    errorBanner.style.paddingRight = 5;
                    errorBanner.style.paddingTop = 3;
                    errorBanner.style.paddingBottom = 3;
                    errorBanner.style.borderBottomLeftRadius = 5;
                    errorBanner.style.borderBottomRightRadius = 5;
                    errorBanner.style.alignItems = Align.Center;

                    var errorIcon = new VisualElement();
                    errorIcon.style.width = 16;
                    errorIcon.style.height = 16;
                    errorIcon.style.marginRight = 5;
                    var icon = EditorGUIUtility.IconContent("console.erroricon.sml").image as Texture2D;
                    errorIcon.style.backgroundImage = icon;
                    errorBanner.Add(errorIcon);

                    var errorLabel = new Label();
                    errorLabel.name = "validation-error-label";
                    errorLabel.style.whiteSpace = WhiteSpace.Normal;
                    errorLabel.style.color = new Color(1f, 0.6f, 0.6f);
                    errorLabel.style.fontSize = 11;
                    errorLabel.style.flexShrink = 1;
                    errorBanner.Add(errorLabel);

                    mainContainer.Add(errorBanner);
                }
                
                string errorMsg = string.Join("\n", logs.Select(l => l.Message.Replace("ValidateInput: ", "")));
                var label = errorBanner.Q<Label>("validation-error-label");
                if (label != null)
                {
                    label.text = errorMsg;
                }
            }
            else
            {
                if (errorBanner != null)
                {
                    errorBanner.RemoveFromHierarchy();
                }
            }
        }

        protected Port CreatePort(Orientation orientation, Direction direction, Port.Capacity capacity, Type type)
        {
            var port = InstantiatePort(orientation, direction, capacity, type);
            port.AddManipulator(new EdgeConnector<Edge>(new DialogueEdgeConnectorListener(GraphView)));
            return port;
        }

        protected void MergePortToHeader(Port port, bool isInput)
        {
            port.AddToClassList("merged-port");
            if (isInput) titleContainer.Insert(0, port);
            else titleContainer.Add(port);
        }

        protected void BeautifyField(VisualElement field, int fontSize = 13, bool forceTransparent = true)
        {
            field.AddToClassList("beautified-field");
            if (fontSize >= 18) field.AddToClassList("beautified-field-large");
            else if (fontSize <= 12) field.AddToClassList("beautified-field-small");
            else field.AddToClassList("beautified-field-normal");

            if (forceTransparent) field.AddToClassList("beautified-field-transparent");
        }
    }

    public class SequenceNode : BaseNode
    {
        public DialogueSequenceSO Target;
        public Port ConditionPort;
        public Port OutputPort;
        private IVisualElementScheduledItem _renameTask;

        public SequenceNode(DialogueGraphView graphView, DialogueSequenceSO seq) : base(graphView, "Dialogue Sequence")
        {
            Target = seq;
            Owner = seq;
            AddToClassList("sequence-node");
            capabilities &= ~Capabilities.Deletable;
            capabilities &= ~Capabilities.Copiable;

            var nameField = new TextField { value = seq.name };
            BeautifyField(nameField, 18, true);
            nameField.AddToClassList("sequence-name-field");
            
            nameField.RegisterValueChangedCallback(evt => {
                string newName = evt.newValue;
                _renameTask?.Pause();
                _renameTask = GraphView.schedule.Execute(() => {
                    if (Target != null && newName != Target.name && !string.IsNullOrWhiteSpace(newName))
                    {
                        string path = AssetDatabase.GetAssetPath(Target);
                        if (!string.IsNullOrEmpty(path))
                        {
                            AssetDatabase.RenameAsset(path, newName);
                            AssetDatabase.SaveAssets();
                            
                            if (GraphView.window is DialogueSequencesWindow seqWindow)
                            {
                                seqWindow.RefreshListOnly();
                            }
                        }
                    }
                }).StartingIn(1000); 
            });
            mainContainer.Insert(1, nameField);

            var speakerField = new ObjectField { objectType = typeof(SpeakerSO), value = seq.SpeakerSO };
            speakerField.AddToClassList("sequence-speaker-field");
            speakerField.RegisterValueChangedCallback(evt => {
                Undo.RecordObject(Target, "Change Speaker");
                Target.SpeakerSO = evt.newValue as SpeakerSO;
                EditorUtility.SetDirty(Target);
            });
            mainContainer.Insert(2, speakerField);

            ConditionPort = CreatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            ConditionPort.portName = "Conditions";
            inputContainer.Add(ConditionPort);

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);
            
            RefreshPorts();
        }
    }

    public class DialogueNode : BaseNode
    {
        public DialogueLine Data;
        public Port InputPort;
        public Port OutputPort;
        public DialogueNode(DialogueGraphView graphView, DialogueLine line, DialogueSequenceSO owner) : base(graphView, "Dialogue Line")
        {
            Data = line;
            Owner = owner;
            AddToClassList("dialogue-node");

            var promptField = new TextField { value = line.Prompt, multiline = true };
            BeautifyField(promptField, 18, true);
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
            
            InputPort = CreatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            InputPort.portName = "";
            MergePortToHeader(InputPort, true);

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);
            
            RefreshPorts();
        }
    }

    public class ChoiceNode : BaseNode
    {
        public DialogueChoice Data;
        public Port InputPort;
        public Port OutputPort;
        public Port SideEffectPort;
        public ChoiceNode(DialogueGraphView graphView, DialogueChoice choice, DialogueSequenceSO owner) : base(graphView, "Choice")
        {
            Data = choice;
            Owner = owner;
            AddToClassList("choice-node");

            var promptField = new TextField { value = choice.Prompt };
            BeautifyField(promptField, 18, true);
            promptField.RegisterCallback<FocusInEvent>(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Edit Choice Prompt");
            });
            promptField.RegisterValueChangedCallback(evt => {
                Data.Prompt = evt.newValue;
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            mainContainer.Insert(1, promptField);

            InputPort = CreatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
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
    }

    public class SideEffectNode : BaseNode
    {
        public ChangeKingdomState Data;
        public Port OutputPort;
        public SideEffectNode(DialogueGraphView graphView, IDialogueSideEffect effect, DialogueSequenceSO owner) : base(graphView, "Kingdom State Change")
        {
            Data = effect as ChangeKingdomState;
            Owner = owner;
            AddToClassList("side-effect-node");

            var row = new VisualElement();
            row.AddToClassList("node-row");

            var aspectField = new ObjectField { objectType = typeof(KingdomAspectSO), value = Data?.Aspect };
            aspectField.AddToClassList("flex-grow-1");
            aspectField.RegisterValueChangedCallback(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Aspect");
                Data.Aspect = evt.newValue as KingdomAspectSO;
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            row.Add(aspectField);

            var deltaField = new IntegerField { value = Data?.Delta ?? 0 };
            BeautifyField(deltaField, 12, false); 
            deltaField.AddToClassList("width-80");
            deltaField.AddToClassList("text-align-right");
            
            UpdateDeltaColor(deltaField);
            deltaField.RegisterCallback<FocusInEvent>(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Delta");
            });
            deltaField.RegisterValueChangedCallback(evt => {
                Data.Delta = evt.newValue;
                UpdateDeltaColor(deltaField);
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            row.Add(deltaField);
            mainContainer.Insert(1, row);

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);

            RefreshPorts();
        }

        private void UpdateDeltaColor(IntegerField field)
        {
            field.RemoveFromClassList("delta-positive");
            field.RemoveFromClassList("delta-negative");
            field.RemoveFromClassList("delta-neutral");

            if (field.value > 0) field.AddToClassList("delta-positive");
            else if (field.value < 0) field.AddToClassList("delta-negative");
            else field.AddToClassList("delta-neutral");
        }
    }

    public class ConditionNode : BaseNode
    {
        public IDialogueCondition Data;
        public Port OutputPort;
        public ConditionNode(DialogueGraphView graphView, IDialogueCondition cond, DialogueSequenceSO owner) : base(graphView, "Condition")
        {
            Data = cond;
            Owner = owner;
            AddToClassList("condition-node");
            
            var row = new VisualElement();
            row.AddToClassList("node-row");

            if (cond is AspectCondition ac)
            {
                title = "Aspect Check Condition";
                var aspectField = new ObjectField { objectType = typeof(KingdomAspectSO), value = ac.Aspect };
                aspectField.AddToClassList("flex-grow-1");
                aspectField.AddToClassList("flex-shrink-1");
                aspectField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Aspect");
                    ac.Aspect = evt.newValue as KingdomAspectSO;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                    GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
                });
                row.Add(aspectField);

                var opField = new EnumField(ac.ComparisonOperator);
                opField.AddToClassList("width-60");
                opField.AddToClassList("flex-shrink-0");
                opField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Operator");
                    ac.ComparisonOperator = (ComparisonOperator)evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                    GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
                });
                row.Add(opField);

                var valField = new IntegerField { value = ac.Value };
                BeautifyField(valField, 13, false); 
                valField.AddToClassList("width-50");
                valField.AddToClassList("flex-shrink-0");
                valField.RegisterCallback<FocusInEvent>(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Value");
                });
                valField.RegisterValueChangedCallback(evt => {
                    ac.Value = evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                    GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
                });
                row.Add(valField);
            }
            else if (cond is EventCountCondition ec)
            {
                title = "Play Count Condition";
                var seqField = new ObjectField { objectType = typeof(DialogueSequenceSO), value = ec.Sequence };
                seqField.AddToClassList("flex-grow-1");
                seqField.AddToClassList("flex-shrink-1");
                seqField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Target Sequence");
                    ec.Sequence = evt.newValue as DialogueSequenceSO;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                    GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
                });
                row.Add(seqField);

                var opField = new EnumField(ec.ComparisonOperator);
                opField.AddToClassList("width-60");
                opField.AddToClassList("flex-shrink-0");
                opField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Operator");
                    ec.ComparisonOperator = (ComparisonOperator)evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                    GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
                });
                row.Add(opField);

                var valField = new IntegerField { value = ec.Count };
                BeautifyField(valField, 13, false); 
                valField.AddToClassList("width-50");
                valField.AddToClassList("flex-shrink-0");
                valField.RegisterCallback<FocusInEvent>(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Count");
                });
                valField.RegisterValueChangedCallback(evt => {
                    ec.Count = evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                    GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
                });
                row.Add(valField);
            }
            mainContainer.Insert(1, row);

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);

            RefreshPorts();
        }
    }
}