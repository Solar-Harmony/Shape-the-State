using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Events;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.Editor.DialogueSystem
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
                graphView.graphViewChanged(change);
            }
            
            if (graphView is DialogueGraphView dgv)
            {
                dgv.schedule.Execute(() => dgv.AutoFormat());
            }
        }
    }

    public class DialogueGraphView : GraphView
    {
        public System.Action OnRequestRefresh;
        public EditorWindow window;
        private DialogueSearchWindow _searchWindow;
        
        public DialogueSequenceSO CurrentSequence { get; private set; }

        private DialogueGraphSerializer _serializer;
        private DialogueGraphLayouter _layouter;

        public DialogueGraphView(EditorWindow editorWindow)
        {
            window = editorWindow;
            
            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ShapeTheState/GameplayEditor/DialogueSystem/DialogueGraph.uss");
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
            _serializer = new DialogueGraphSerializer(this);
            _layouter = new DialogueGraphLayouter();

            serializeGraphElements = DialogueGraphClipboard.SerializeGraphElements;
            canPasteSerializedData = DialogueGraphClipboard.CanPasteSerializedData;
            unserializeAndPaste = (op, data) => DialogueGraphClipboard.UnserializeAndPaste(this, data);
        }

        public void Populate(DialogueSequenceSO sequence)
        {
            CurrentSequence = sequence;
            graphViewChanged = null;
            DeleteElements(graphElements);
            
            if (sequence != null)
            {
                _serializer.Populate(sequence);
            }

            graphViewChanged = OnGraphViewChanged;
            ValidateAllNodes();
            
            schedule.Execute(FrameAllSmoothly).StartingIn(50);
        }

        public void FrameAllSmoothly()
        {
            var nodes = graphElements.ToList().OfType<Node>().ToList();
            if (nodes.Count == 0) return;

            Rect rect = nodes[0].GetPosition();
            foreach (var n in nodes.Skip(1))
            {
                var pos = n.GetPosition();
                rect.xMin = Mathf.Min(rect.xMin, pos.xMin);
                rect.yMin = Mathf.Min(rect.yMin, pos.yMin);
                rect.xMax = Mathf.Max(rect.xMax, pos.xMax);
                rect.yMax = Mathf.Max(rect.yMax, pos.yMax);
            }

            rect.xMin -= 50;
            rect.yMin -= 50;
            rect.xMax += 50;
            rect.yMax += 50;

            float windowWidth = layout.width;
            float windowHeight = layout.height;
            if (windowWidth <= 0 || windowHeight <= 0)
            {
                // If view hasn't been laid out yet, use the current window size as a fallback
                if (window != null && window.position.width > 0)
                {
                    windowWidth = window.position.width;
                    windowHeight = window.position.height;
                }
                else
                {
                    FrameAll();
                    return;
                }
            }

            float scaleX = windowWidth / rect.width;
            float scaleY = windowHeight / rect.height;
            float targetScale = Mathf.Min(scaleX, scaleY);
            targetScale = Mathf.Clamp(targetScale, minScale, maxScale);

            Vector3 targetPosition = new Vector3(-rect.center.x * targetScale + windowWidth / 2, -rect.center.y * targetScale + windowHeight / 2, 0);

#pragma warning disable CS0618
            var startPos = viewTransform.position;
            var startScale = viewTransform.scale;
#pragma warning restore CS0618
            var targetScaleVec = new Vector3(targetScale, targetScale, 1);

            var startTimestamp = EditorApplication.timeSinceStartup;
            const float duration = 0.3f;

            this.schedule.Execute(() => {
                float t = (float)(EditorApplication.timeSinceStartup - startTimestamp) / duration;
                if (t > 1) t = 1;

                float st = t * t * (3 - 2 * t);
                
                var lerpedPos = Vector3.Lerp(startPos, targetPosition, st);
                var lerpedScale = Vector3.Lerp(startScale, targetScaleVec, st);
                
                UpdateViewTransform(lerpedPos, lerpedScale);

                if (t >= 1) return;
            }).Until(() => EditorApplication.timeSinceStartup - startTimestamp >= duration);
        }

        public void AutoFormat()
        {
            var seqNode = graphElements.ToList().OfType<SequenceNode>().FirstOrDefault();
            if (seqNode != null)
            {
                _layouter.AutoFormat(seqNode);
            }
        }

        public void TriggerGraphViewChanged()
        {
            if (graphViewChanged != null)
            {
                graphViewChanged(new GraphViewChange());
            }
        }

        private GraphViewChange OnGraphViewChanged(GraphViewChange change)
        {
            if (change.elementsToRemove != null)
            {
                var edgesToRemove = new List<Edge>();
                foreach (var element in change.elementsToRemove)
                {
                    if (element is Edge edge) edgesToRemove.Add(edge);
                    else if (element is Node node)
                    {
                        foreach (var port in node.Query<Port>().ToList())
                        {
                            foreach (var connectedEdge in port.connections)
                                edgesToRemove.Add(connectedEdge);
                        }
                    }
                }

                foreach (var edge in edgesToRemove)
                {
                    if (!change.elementsToRemove.Contains(edge))
                        change.elementsToRemove.Add(edge);
                }
            }

            this.schedule.Execute(SyncAndValidate);
            return change;
        }

        private void SyncAndValidate()
        {
            if (CurrentSequence == null) return;

            if (window is DialogueGraphWindow seqWindow)
            {
                seqWindow.IgnoreRefreshes(1f);
            }
            
            _serializer.SyncSOFromGraph(CurrentSequence);
            ValidateAllNodes();
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            OpenSearchWindow(evt.mousePosition, null);
        }

        public void OpenSearchWindow(Vector2 mousePosition, Port sourcePort)
        {
            _searchWindow.Init(this, sourcePort);
            var screenPos = GUIUtility.GUIToScreenPoint(mousePosition);
            UnityEditor.Experimental.GraphView.SearchWindow.Open(new SearchWindowContext(screenPos, 240, 320), _searchWindow);
        }

        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            return ports.Where(p => {
                if (p.direction == startPort.direction || p.node == startPort.node) return false;
                
                // Allow trees explicitly, no arbitrary ancestors check here since UI enforces single input capacity for structural merging 
                // and the backend is a tree. Input capacities naturally prevent merging.

                var outputPort = startPort.direction == Direction.Output ? startPort : p;
                var inputPort = startPort.direction == Direction.Input ? startPort : p;

                if (outputPort.node is SequenceNode sn && inputPort.node is DialogueNode)
                    return !outputPort.connections.Any();

                if (outputPort.node is DialogueNode dn)
                {
                    if (inputPort.node is ChoiceNode cn && inputPort == cn.InputPort)
                        return !outputPort.connections.Any(c => c.input.node is DialogueNode);
                    if (inputPort.node is DialogueNode)
                        return !outputPort.connections.Any();
                }

                if (outputPort.node is ChoiceNode cn2 && inputPort.node is DialogueNode)
                    return !outputPort.connections.Any();

                if (outputPort.node is SideEffectNode && inputPort.node is ChoiceNode cn3 && inputPort == cn3.SideEffectPort)
                    return true;

                if (outputPort.node is ConditionNode && inputPort.node is SequenceNode sn2 && inputPort == sn2.ConditionPort)
                    return true;
                
                return false;
            }).ToList();
        }

        public void ValidateAllNodes()
        {
            if (CurrentSequence == null) return;
            
            var so = new SerializedObject(CurrentSequence);
            var nodes = graphElements.ToList().OfType<BaseNode>().ToList();
            
            // To properly assign errors, we can use the validation logic on the SO and route it back.
            // For now, we clear all errors, then traverse the properties just like the original logic did.
            // Moving fully decoupled validation is complex without ID mapping in the data structure, 
            // so we preserve the validation behavior but isolated here.

            foreach (var node in nodes) node.SetValidationErrors(null);

            var seqNode = nodes.OfType<SequenceNode>().FirstOrDefault();
            if (seqNode == null) return;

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
    }
}