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
    public class SquareEdge : Edge
    {
        public SquareEdge()
        {
            style.backgroundColor = Color.clear;
        }

        public override void OnPortChanged(bool isInput)
        {
            base.OnPortChanged(isInput);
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
                tree.Add(new SearchTreeEntry(new GUIContent("Aspect Check Condition")) { level = 1, userData = "aspect_cond" });
                tree.Add(new SearchTreeEntry(new GUIContent("Play Count Condition")) { level = 1, userData = "play_cond" });
                tree.Add(new SearchTreeEntry(new GUIContent("Kingdom State Change")) { level = 1, userData = "side_effect" });
            }
            else
            {
                Node sourceNode = _sourcePort.node;
                if (_sourcePort.direction == Direction.Output)
                {
                    if (sourceNode is DialogueNode || sourceNode is SequenceNode)
                        tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Choice")) { level = 1, userData = "choice" });
                    
                    if (sourceNode is ChoiceNode)
                        tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Line")) { level = 1, userData = "line" });

                    if (sourceNode is ConditionNode)
                        tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Sequence Root")) { level = 1, userData = "sequence" });

                    if (sourceNode is SideEffectNode)
                        tree.Add(new SearchTreeEntry(new GUIContent("Choice")) { level = 1, userData = "choice" });
                }
                else // Input port
                {
                    if (sourceNode is ChoiceNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Dialogue Line")) { level = 1, userData = "line" });
                        tree.Add(new SearchTreeEntry(new GUIContent("Kingdom State Change")) { level = 1, userData = "side_effect" });
                    }
                    if (sourceNode is DialogueNode)
                    {
                        tree.Add(new SearchTreeEntry(new GUIContent("Choice")) { level = 1, userData = "choice" });
                        tree.Add(new SearchTreeEntry(new GUIContent("Sequence Root")) { level = 1, userData = "sequence" });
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
                    newNode = new DialogueNode(line, null);
                    break;
                case "choice":
                    var choice = new DialogueChoice { Prompt = "New Choice", FollowUpLines = new List<DialogueLine>(), SideEffects = new IDialogueSideEffect[0] };
                    newNode = new ChoiceNode(choice, null);
                    break;
                case "aspect_cond":
                    newNode = new ConditionNode(new AspectCondition(), null);
                    break;
                case "play_cond":
                    newNode = new ConditionNode(new EventCountCondition(), null);
                    break;
                case "side_effect":
                    newNode = new SideEffectNode(new ChangeKingdomState(), null);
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
                        edge.input.Connect(edge);
                        edge.output.Connect(edge);
                        _graphView.AddElement(edge);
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

        public DialogueGraphView(EditorWindow editorWindow)
        {
            window = editorWindow;
            style.flexGrow = 1;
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
            DeleteElements(graphElements);

            float currentY = 0;
            foreach (var seq in sequences)
            {
                if (seq == null) continue;

                var seqNode = new SequenceNode(seq);
                seqNode.SetPosition(new Rect(0, currentY, 300, 120));
                AddElement(seqNode);

                if (seq.Conditions != null)
                {
                    float condHeight = seq.Conditions.Count * 120;
                    float condY = currentY - (condHeight / 2f) + 60;
                    foreach (var cond in seq.Conditions)
                    {
                        var condNode = new ConditionNode(cond, seq);
                        condNode.SetPosition(new Rect(-450, condY, 320, 100));
                        AddElement(condNode);
                        Connect(condNode.OutputPort, seqNode.ConditionPort);
                        condY += 120;
                    }
                }

                float sequenceHeight = DrawLines(seq.Lines, seq, seqNode, seqNode.OutputPort, new Vector2(400, currentY), "");
                currentY += sequenceHeight + 350;
            }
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

        private float DrawLines(List<DialogueLine> lines, DialogueSequenceSO owner, Node parentNode, Port parentPort, Vector2 pos, string incomingPortName)
        {
            if (lines == null || lines.Count == 0) return 150;

            float totalHeight = 0;
            Node previousNode = parentNode;
            Port previousPort = parentPort;
            Vector2 currentPos = pos;

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var node = new DialogueNode(line, owner);
                node.SetPosition(new Rect(currentPos, new Vector2(350, 200)));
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
                        var choiceNode = new ChoiceNode(choice, owner);
                        
                        float xOffset = 0;
                        if (choice.SideEffects != null && choice.SideEffects.Length > 0)
                        {
                            float seHeight = choice.SideEffects.Length * 120;
                            float seY = childY - (seHeight / 2f) + 60;
                            foreach (var se in choice.SideEffects)
                            {
                                var seNode = new SideEffectNode(se, owner);
                                seNode.SetPosition(new Rect(currentPos.x + 400, seY, 300, 100));
                                AddElement(seNode);
                                Connect(seNode.OutputPort, choiceNode.InputPort);
                                seY += 120;
                            }
                            xOffset = 320;
                        }

                        choiceNode.SetPosition(new Rect(currentPos.x + 400 + xOffset, childY, 260, 100));
                        AddElement(choiceNode);
                        
                        // Default Edge for now to ensure it works, we'll style it later
                        var edge = new Edge { output = choicesPort, input = choiceNode.InputPort };
                        edge.input.Connect(edge);
                        edge.output.Connect(edge);
                        AddElement(edge);

                        List<DialogueLine> nextLines = choice.FollowUpLines != null && choice.FollowUpLines.Count > 0 
                            ? choice.FollowUpLines 
                            : (i + 1 < lines.Count ? lines.Skip(i + 1).ToList() : null);

                        float h = DrawLines(nextLines, owner, choiceNode, choiceNode.OutputPort, new Vector2(currentPos.x + 750 + xOffset, childY), "choice");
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
                    if (edge.output.node is DialogueNode ln && edge.input.node is ChoiceNode cn)
                    {
                        Undo.RecordObject(ln.Owner, "Add Choice");
                        if (!ln.Data.Choices.Contains(cn.Data)) ln.Data.Choices.Add(cn.Data);
                        cn.Owner = ln.Owner;
                        EditorUtility.SetDirty(ln.Owner);
                    }
                    else if (edge.output.node is ChoiceNode cn2 && edge.input.node is DialogueNode ln2)
                    {
                        Undo.RecordObject(cn2.Owner, "Add Follow-up");
                        if (!cn2.Data.FollowUpLines.Contains(ln2.Data)) cn2.Data.FollowUpLines.Add(ln2.Data);
                        ln2.Owner = cn2.Owner;
                        EditorUtility.SetDirty(cn2.Owner);
                    }
                    else if (edge.output.node is SideEffectNode sn && edge.input.node is ChoiceNode cn3)
                    {
                        Undo.RecordObject(cn3.Owner, "Add Side Effect");
                        var list = cn3.Data.SideEffects?.ToList() ?? new List<IDialogueSideEffect>();
                        if (!list.Contains(sn.Data))
                        {
                            list.Add(sn.Data);
                            cn3.Data.SideEffects = list.ToArray();
                            sn.Owner = cn3.Owner;
                        }
                        EditorUtility.SetDirty(cn3.Owner);
                    }
                }
            }

            if (change.elementsToRemove != null)
            {
                foreach (var element in change.elementsToRemove)
                {
                    if (element is Edge edge)
                    {
                        if (edge.output.node is DialogueNode ln && edge.input.node is ChoiceNode cn && ln.Owner != null)
                        {
                            Undo.RecordObject(ln.Owner, "Remove Choice");
                            ln.Data.Choices.Remove(cn.Data);
                            EditorUtility.SetDirty(ln.Owner);
                        }
                        else if (edge.output.node is ChoiceNode cn2 && edge.input.node is DialogueNode ln2 && cn2.Owner != null)
                        {
                            Undo.RecordObject(cn2.Owner, "Remove Follow-up");
                            cn2.Data.FollowUpLines.Remove(ln2.Data);
                            EditorUtility.SetDirty(cn2.Owner);
                        }
                        else if (edge.output.node is SideEffectNode sn && edge.input.node is ChoiceNode cn3 && cn3.Owner != null)
                        {
                            Undo.RecordObject(cn3.Owner, "Remove Side Effect");
                            var list = cn3.Data.SideEffects.ToList();
                            list.Remove(sn.Data);
                            cn3.Data.SideEffects = list.ToArray();
                            EditorUtility.SetDirty(cn3.Owner);
                        }
                    }
                }
            }

            return change;
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            _searchWindow.Init(this, null);
            SearchWindow.Open(new SearchWindowContext(evt.mousePosition), _searchWindow);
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

                if (startPort.node is DialogueNode && p.node is ChoiceNode) return true;
                if (startPort.node is ChoiceNode && p.node is DialogueNode) return true;
                if (startPort.node is SequenceNode && p.node is DialogueNode) return true;
                if (startPort.node is SideEffectNode && p.node is ChoiceNode) return true;
                if (startPort.node is ConditionNode && p.node is SequenceNode) return true;
                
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
        protected BaseNode(string headerTitle, Color headerColor)
        {
            title = headerTitle;
            titleContainer.style.backgroundColor = headerColor;
            titleContainer.style.alignItems = Align.Center;
            titleContainer.style.paddingTop = 0;
            titleContainer.style.paddingBottom = 0;
            
            var titleLabel = titleContainer.Q<Label>("title-label");
            if (titleLabel != null)
            {
                titleLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
                titleLabel.style.flexGrow = 1;
                titleLabel.style.marginLeft = 5;
            }

            var titleButton = titleContainer.Q<VisualElement>("title-button-container");
            if (titleButton != null) titleButton.style.display = DisplayStyle.None;
        }

        protected void MergePortToHeader(Port port, bool isInput)
        {
            port.style.height = 20;
            var label = port.Q<Label>();
            if (label != null) label.style.display = DisplayStyle.None;
            if (isInput) titleContainer.Insert(0, port);
            else titleContainer.Add(port);
        }

        protected void BeautifyField(VisualElement field, int fontSize = 13, bool forceTransparent = true)
        {
            field.style.fontSize = fontSize;
            field.style.marginLeft = 0;
            field.style.marginRight = 0;
            field.style.paddingLeft = 8;
            field.style.paddingRight = 8;
            field.style.paddingTop = 4;
            field.style.paddingBottom = 4;

            if (forceTransparent)
            {
                field.style.backgroundColor = new Color(0,0,0,0);
                field.style.borderTopWidth = 0;
                field.style.borderBottomWidth = 0;
                field.style.borderLeftWidth = 0;
                field.style.borderRightWidth = 0;
            }

            field.RegisterCallback<AttachToPanelEvent>(evt => ApplyFieldStylingRecursive(field, fontSize, forceTransparent));
            ApplyFieldStylingRecursive(field, fontSize, forceTransparent);
        }

        private void ApplyFieldStylingRecursive(VisualElement element, int fontSize, bool forceTransparent)
        {
            element.style.fontSize = fontSize;
            if (element is TextElement te) te.style.fontSize = fontSize;

            // Specifically target the background and border of input fields
            if (forceTransparent && (element.name == "unity-text-input" || element.GetClasses().Contains("unity-base-field__input")))
            {
                element.style.backgroundColor = new Color(0,0,0,0);
                element.style.borderTopWidth = 0;
                element.style.borderBottomWidth = 0;
                element.style.borderLeftWidth = 0;
                element.style.borderRightWidth = 0;
            }
            
            foreach (var child in element.Children())
            {
                ApplyFieldStylingRecursive(child, fontSize, forceTransparent);
            }
        }
    }

    public class SequenceNode : BaseNode
    {
        public DialogueSequenceSO Target;
        public Port ConditionPort;
        public Port OutputPort;
        public SequenceNode(DialogueSequenceSO seq) : base("Dialogue Sequence", new Color(0.4f, 0.15f, 0.45f))
        {
            Target = seq;
            Owner = seq;

            var nameField = new TextField { value = seq.name };
            BeautifyField(nameField, 18, true);
            nameField.style.unityFontStyleAndWeight = FontStyle.Bold;
            nameField.RegisterValueChangedCallback(evt => {
                string path = AssetDatabase.GetAssetPath(Target);
                AssetDatabase.RenameAsset(path, evt.newValue);
                AssetDatabase.SaveAssets();
            });
            mainContainer.Insert(1, nameField);

            var speakerField = new ObjectField { objectType = typeof(SpeakerSO), value = seq.SpeakerSO };
            speakerField.style.flexGrow = 1;
            speakerField.style.marginLeft = 8;
            speakerField.style.marginRight = 8;
            speakerField.style.marginBottom = 8;
            speakerField.RegisterValueChangedCallback(evt => {
                Undo.RecordObject(Target, "Change Speaker");
                Target.SpeakerSO = evt.newValue as SpeakerSO;
                EditorUtility.SetDirty(Target);
            });
            mainContainer.Insert(2, speakerField);

            ConditionPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            ConditionPort.portName = "Conditions";
            inputContainer.Add(ConditionPort);

            OutputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);
            
            style.width = 300;
            RefreshPorts();
        }
    }

    public class DialogueNode : BaseNode
    {
        public DialogueLine Data;
        public Port InputPort;
        public Port OutputPort;
        public DialogueNode(DialogueLine line, DialogueSequenceSO owner) : base("Dialogue Line", new Color(0.12f, 0.35f, 0.45f))
        {
            Data = line;
            Owner = owner;

            var promptField = new TextField { value = line.Prompt, multiline = true };
            BeautifyField(promptField, 18, true);
            promptField.style.whiteSpace = WhiteSpace.Normal;
            promptField.style.flexGrow = 1;
            promptField.RegisterValueChangedCallback(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Edit Prompt");
                Data.Prompt = evt.newValue;
                if (Owner != null) EditorUtility.SetDirty(Owner);
            });
            mainContainer.Insert(1, promptField);
            
            InputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            InputPort.portName = "";
            MergePortToHeader(InputPort, true);

            OutputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);
            
            style.width = 400;
            RefreshPorts();
        }
    }

    public class ChoiceNode : BaseNode
    {
        public DialogueChoice Data;
        public Port InputPort;
        public Port OutputPort;
        public ChoiceNode(DialogueChoice choice, DialogueSequenceSO owner) : base("Choice", new Color(0.45f, 0.25f, 0.12f))
        {
            Data = choice;
            Owner = owner;

            var promptField = new TextField { value = choice.Prompt };
            BeautifyField(promptField, 18, true);
            promptField.RegisterValueChangedCallback(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Edit Choice Prompt");
                Data.Prompt = evt.newValue;
                if (Owner != null) EditorUtility.SetDirty(Owner);
            });
            mainContainer.Insert(1, promptField);

            InputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            InputPort.portName = "";
            MergePortToHeader(InputPort, true);

            OutputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);

            style.width = 300;
            RefreshPorts();
        }
    }

    public class SideEffectNode : BaseNode
    {
        public ChangeKingdomState Data;
        public Port OutputPort;
        public SideEffectNode(IDialogueSideEffect effect, DialogueSequenceSO owner) : base("Kingdom State Change", new Color(0.15f, 0.35f, 0.15f))
        {
            Data = effect as ChangeKingdomState;
            Owner = owner;

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.paddingLeft = 8;
            row.style.paddingRight = 8;
            row.style.paddingBottom = 4;

            var aspectField = new ObjectField { objectType = typeof(KingdomAspectSO), value = Data?.Aspect };
            aspectField.style.flexGrow = 1;
            aspectField.RegisterValueChangedCallback(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Aspect");
                Data.Aspect = evt.newValue as KingdomAspectSO;
                if (Owner != null) EditorUtility.SetDirty(Owner);
            });
            row.Add(aspectField);

            var deltaField = new IntegerField { value = Data?.Delta ?? 0 };
            BeautifyField(deltaField, 12, false); 
            deltaField.style.width = 80;
            var deltaInput = deltaField.Q("unity-text-input");
            if (deltaInput != null) {
                deltaInput.style.unityTextAlign = TextAnchor.MiddleRight;
            }
            
            UpdateDeltaColor(deltaField);
            deltaField.RegisterValueChangedCallback(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Delta");
                Data.Delta = evt.newValue;
                UpdateDeltaColor(deltaField);
                if (Owner != null) EditorUtility.SetDirty(Owner);
            });
            row.Add(deltaField);
            mainContainer.Insert(1, row);

            OutputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);

            style.width = 320;
            RefreshPorts();
        }

        private void UpdateDeltaColor(IntegerField field)
        {
            var input = field.Q("unity-text-input");
            if (input != null)
            {
                if (field.value > 0) input.style.color = new Color(0.5f, 1f, 0.5f);
                else if (field.value < 0) input.style.color = new Color(1f, 0.5f, 0.5f);
                else input.style.color = new Color(1f, 0.7f, 0.2f);
            }
        }
    }

    public class ConditionNode : BaseNode
    {
        public IDialogueCondition Data;
        public Port OutputPort;
        public ConditionNode(IDialogueCondition cond, DialogueSequenceSO owner) : base("Condition", new Color(0.1f, 0.3f, 0.3f))
        {
            Data = cond;
            Owner = owner;
            
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.paddingLeft = 8;
            row.style.paddingRight = 8;
            row.style.paddingBottom = 4;

            if (cond is AspectCondition ac)
            {
                title = "Aspect Check Condition";
                var aspectField = new ObjectField { objectType = typeof(KingdomAspectSO), value = ac.Aspect };
                aspectField.style.flexGrow = 1;
                aspectField.style.flexShrink = 1;
                aspectField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Aspect");
                    ac.Aspect = evt.newValue as KingdomAspectSO;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                });
                row.Add(aspectField);

                var opField = new EnumField(ac.ComparisonOperator);
                opField.style.width = 60;
                opField.style.flexShrink = 0;
                opField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Operator");
                    ac.ComparisonOperator = (ComparisonOperator)evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                });
                row.Add(opField);

                var valField = new IntegerField { value = ac.Value };
                BeautifyField(valField, 13, false); 
                valField.style.width = 50;
                valField.style.flexShrink = 0;
                valField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Value");
                    ac.Value = evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                });
                row.Add(valField);
            }
            else if (cond is EventCountCondition ec)
            {
                title = "Play Count Condition";
                var seqField = new ObjectField { objectType = typeof(DialogueSequenceSO), value = ec.Sequence };
                seqField.style.flexGrow = 1;
                seqField.style.flexShrink = 1;
                seqField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Target Sequence");
                    ec.Sequence = evt.newValue as DialogueSequenceSO;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                });
                row.Add(seqField);

                var opField = new EnumField(ec.ComparisonOperator);
                opField.style.width = 60;
                opField.style.flexShrink = 0;
                opField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Operator");
                    ec.ComparisonOperator = (ComparisonOperator)evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                });
                row.Add(opField);

                var valField = new IntegerField { value = ec.Count };
                BeautifyField(valField, 13, false); 
                valField.style.width = 50;
                valField.style.flexShrink = 0;
                valField.RegisterValueChangedCallback(evt => {
                    if (Owner != null) Undo.RecordObject(Owner, "Change Count");
                    ec.Count = evt.newValue;
                    if (Owner != null) EditorUtility.SetDirty(Owner);
                });
                row.Add(valField);
            }
            mainContainer.Insert(1, row);

            OutputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);

            style.width = 400;
            RefreshPorts();
        }
    }
}