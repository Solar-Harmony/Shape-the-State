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
            if (graphView.graphViewChanged != null)
            {
                change = graphView.graphViewChanged(change);
            }

            if (change.edgesToCreate != null)
            {
                foreach (var e in change.edgesToCreate)
                {
                    graphView.AddElement(e);
                    e.input.Connect(e);
                    e.output.Connect(e);
                }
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
                case "line":
                    var line = new DialogueLine { Prompt = "New Prompt", Choices = new List<DialogueChoice>() };
                    newNode = new DialogueNode(_graphView, line, null);
                    break;
                case "choice":
                    var choice = new DialogueChoice { Prompt = "New Choice", FollowUpLines = new List<DialogueLine>(), SideEffects = new IDialogueSideEffect[0] };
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
                        var edge = new Edge { output = _sourcePort.direction == Direction.Output ? _sourcePort : targetPort, input = _sourcePort.direction == Direction.Input ? _sourcePort : targetPort };
                        var change = new GraphViewChange { edgesToCreate = new List<Edge> { edge } };
                        _graphView.graphViewChanged?.Invoke(change);
                        
                        _graphView.AddElement(edge);
                        edge.input.Connect(edge);
                        edge.output.Connect(edge);
                    }
                }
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
                        condNode.SetPosition(new Rect(new Vector2(-450, condY), Vector2.zero));
                        AddElement(condNode);
                        Connect(condNode.OutputPort, seqNode.ConditionPort);
                        condY += 120;
                    }
                }

                float sequenceHeight = DrawLines(seq.Lines, seq, seqNode, seqNode.OutputPort, new Vector2(400, currentY));
                currentY += sequenceHeight + 350;
            }
            
            graphViewChanged = OnGraphViewChanged; // Re-enable event after population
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
            var startPos = viewTransform.position;
            var startScale = viewTransform.scale;
            var targetScaleVec = new Vector3(targetScale, targetScale, 1);

            var startTimestamp = EditorApplication.timeSinceStartup;
            const float duration = 0.3f;

            this.schedule.Execute(() => {
                float t = (float)(EditorApplication.timeSinceStartup - startTimestamp) / duration;
                if (t > 1) t = 1;

                // Smoothstep
                float st = t * t * (3 - 2 * t);
                
                viewTransform.position = Vector3.Lerp(startPos, targetPosition, st);
                viewTransform.scale = Vector3.Lerp(startScale, targetScaleVec, st);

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
                        if (choice.SideEffects != null && choice.SideEffects.Length > 0)
                        {
                            float seHeight = choice.SideEffects.Length * 120;
                            float seY = childY - (seHeight / 2f) + 60;
                            foreach (var se in choice.SideEffects)
                            {
                                var seNode = new SideEffectNode(this, se, owner);
                                seNode.SetPosition(new Rect(new Vector2(currentPos.x + 400, seY), Vector2.zero));
                                AddElement(seNode);
                                Connect(seNode.OutputPort, choiceNode.SideEffectPort);
                                seY += 120;
                            }
                            xOffset = 320;
                        }

                        choiceNode.SetPosition(new Rect(new Vector2(currentPos.x + 400 + xOffset, childY), Vector2.zero));
                        AddElement(choiceNode);
                        
                        // Default Edge for now to ensure it works, we'll style it later
                        var edge = new Edge { output = choicesPort, input = choiceNode.InputPort };
                        edge.input.Connect(edge);
                        edge.output.Connect(edge);
                        AddElement(edge);

                        List<DialogueLine> nextLines = choice.FollowUpLines != null && choice.FollowUpLines.Count > 0 
                            ? choice.FollowUpLines 
                            : (i + 1 < lines.Count ? lines.Skip(i + 1).ToList() : null);

                        float h = DrawLines(nextLines, owner, choiceNode, choiceNode.OutputPort, new Vector2(currentPos.x + 750 + xOffset, childY));
                        childY += h + 120;
                    }

                    totalHeight = Mathf.Max(totalHeight, subtreeHeight);
                    return totalHeight;
                }
                else if (i + 1 < lines.Count)
                {
                    previousNode = node;
                    previousPort = node.OutputPort; 
                    currentPos.x += 500;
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
            if (change.edgesToCreate != null)
            {
                foreach (var edge in change.edgesToCreate)
                {
                    if (edge.output.node is SequenceNode sn && edge.input.node is DialogueNode ln)
                    {
                        Undo.RecordObject(sn.Owner, "Set Start Line");
                        if (!sn.Target.Lines.Contains(ln.Data)) sn.Target.Lines.Insert(0, ln.Data);
                        ln.Owner = sn.Owner;
                        EditorUtility.SetDirty(sn.Owner);
                    }
                    else if (edge.output.node is DialogueNode lnSource && edge.input.node is ChoiceNode cn)
                    {
                        Undo.RecordObject(lnSource.Owner, "Add Choice");
                        if (!lnSource.Data.Choices.Contains(cn.Data)) lnSource.Data.Choices.Add(cn.Data);
                        cn.Owner = lnSource.Owner;
                        EditorUtility.SetDirty(lnSource.Owner);
                    }
                    else if (edge.output.node is DialogueNode lnSource2 && edge.input.node is DialogueNode lnTarget)
                    {
                        var list = FindDialogueLineList(lnSource2.Owner, lnSource2.Data);
                        if (list != null)
                        {
                            Undo.RecordObject(lnSource2.Owner, "Add Follow-up Line");
                            int index = list.IndexOf(lnSource2.Data);
                            if (!list.Contains(lnTarget.Data)) list.Insert(index + 1, lnTarget.Data);
                            lnTarget.Owner = lnSource2.Owner;
                            EditorUtility.SetDirty(lnSource2.Owner);
                        }
                    }
                    else if (edge.output.node is ChoiceNode cn2 && edge.input.node is DialogueNode ln2)
                    {
                        Undo.RecordObject(cn2.Owner, "Add Follow-up");
                        if (!cn2.Data.FollowUpLines.Contains(ln2.Data)) cn2.Data.FollowUpLines.Add(ln2.Data);
                        ln2.Owner = cn2.Owner;
                        EditorUtility.SetDirty(cn2.Owner);
                    }
                    else if (edge.output.node is SideEffectNode sdn && edge.input.node is ChoiceNode cn3 && edge.input == cn3.SideEffectPort)
                    {
                        Undo.RecordObject(cn3.Owner, "Add Side Effect");
                        var list = cn3.Data.SideEffects?.ToList() ?? new List<IDialogueSideEffect>();
                        if (!list.Contains(sdn.Data))
                        {
                            list.Add(sdn.Data);
                            cn3.Data.SideEffects = list.ToArray();
                            sdn.Owner = cn3.Owner;
                        }
                        EditorUtility.SetDirty(cn3.Owner);
                    }
                    else if (edge.output.node is ConditionNode condNode && edge.input.node is SequenceNode seqNode && edge.input == seqNode.ConditionPort)
                    {
                        Undo.RecordObject(seqNode.Owner, "Add Condition");
                        if (!seqNode.Target.Conditions.Contains(condNode.Data)) seqNode.Target.Conditions.Add(condNode.Data);
                        condNode.Owner = seqNode.Owner;
                        EditorUtility.SetDirty(seqNode.Owner);
                    }
                }
            }

            if (change.elementsToRemove != null)
            {
                foreach (var element in change.elementsToRemove)
                {
                    if (element is Edge edge)
                    {
                        if (edge.output.node is SequenceNode sn && edge.input.node is DialogueNode ln && sn.Owner != null)
                        {
                            Undo.RecordObject(sn.Owner, "Remove Start Line");
                            sn.Target.Lines.Remove(ln.Data);
                            EditorUtility.SetDirty(sn.Owner);
                        }
                        else if (edge.output.node is DialogueNode ln2 && edge.input.node is ChoiceNode cn && ln2.Owner != null)
                        {
                            Undo.RecordObject(ln2.Owner, "Remove Choice");
                            ln2.Data.Choices.Remove(cn.Data);
                            EditorUtility.SetDirty(ln2.Owner);
                        }
                        else if (edge.output.node is DialogueNode lnSource && edge.input.node is DialogueNode lnTarget && lnSource.Owner != null)
                        {
                            var list = FindDialogueLineList(lnSource.Owner, lnSource.Data);
                            if (list != null)
                            {
                                Undo.RecordObject(lnSource.Owner, "Remove Follow-up Line");
                                list.Remove(lnTarget.Data);
                                EditorUtility.SetDirty(lnSource.Owner);
                            }
                        }
                        else if (edge.output.node is ChoiceNode cn2 && edge.input.node is DialogueNode ln3 && cn2.Owner != null)
                        {
                            Undo.RecordObject(cn2.Owner, "Remove Follow-up");
                            cn2.Data.FollowUpLines.Remove(ln3.Data);
                            EditorUtility.SetDirty(cn2.Owner);
                        }
                        else if (edge.output.node is SideEffectNode sn2 && edge.input.node is ChoiceNode cn3 && edge.input == cn3.SideEffectPort && cn3.Owner != null)
                        {
                            Undo.RecordObject(cn3.Owner, "Remove Side Effect");
                            var list = cn3.Data.SideEffects.ToList();
                            list.Remove(sn2.Data);
                            cn3.Data.SideEffects = list.ToArray();
                            EditorUtility.SetDirty(cn3.Owner);
                        }
                        else if (edge.output.node is ConditionNode condNode && edge.input.node is SequenceNode seqNode && edge.input == seqNode.ConditionPort && seqNode.Owner != null)
                        {
                            Undo.RecordObject(seqNode.Owner, "Remove Condition");
                            seqNode.Target.Conditions.Remove(condNode.Data);
                            EditorUtility.SetDirty(seqNode.Owner);
                        }
                    }
                }
            }

            return change;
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

        private void CreateNewSequenceAsset()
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

        private List<DialogueLine> FindDialogueLineList(DialogueSequenceSO sequence, DialogueLine lineToFind)
        {
            if (sequence.Lines.Contains(lineToFind)) return sequence.Lines;
            
            foreach (var line in sequence.Lines)
            {
                var result = FindDialogueLineListRecursive(line, lineToFind);
                if (result != null) return result;
            }
            return null;
        }

        private List<DialogueLine> FindDialogueLineListRecursive(DialogueLine parentLine, DialogueLine lineToFind)
        {
            if (parentLine.Choices == null) return null;
            foreach (var choice in parentLine.Choices)
            {
                if (choice.FollowUpLines.Contains(lineToFind)) return choice.FollowUpLines;
                foreach (var line in choice.FollowUpLines)
                {
                    var result = FindDialogueLineListRecursive(line, lineToFind);
                    if (result != null) return result;
                }
            }
            return null;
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
        public SequenceNode(DialogueGraphView graphView, DialogueSequenceSO seq) : base(graphView, "Dialogue Sequence")
        {
            Target = seq;
            Owner = seq;
            AddToClassList("sequence-node");

            var nameField = new TextField { value = seq.name };
            BeautifyField(nameField, 18, true);
            nameField.AddToClassList("sequence-name-field");
            nameField.RegisterValueChangedCallback(evt => {
                string path = AssetDatabase.GetAssetPath(Target);
                AssetDatabase.RenameAsset(path, evt.newValue);
                AssetDatabase.SaveAssets();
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
                });
                row.Add(aspectField);

                var opField = new EnumField(ac.ComparisonOperator);
                opField.AddToClassList("width-60");
                opField.AddToClassList("flex-shrink-0");
                opField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Operator");
                    ac.ComparisonOperator = (ComparisonOperator)evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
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
                });
                row.Add(seqField);

                var opField = new EnumField(ec.ComparisonOperator);
                opField.AddToClassList("width-60");
                opField.AddToClassList("flex-shrink-0");
                opField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Operator");
                    ec.ComparisonOperator = (ComparisonOperator)evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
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