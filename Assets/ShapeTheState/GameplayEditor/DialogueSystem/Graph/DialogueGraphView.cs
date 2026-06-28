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
            if (evt.target is Node || (evt.target as VisualElement)?.GetFirstAncestorOfType<Node>() != null) return;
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

                if (outputPort.node is BaseNode outNode && inputPort.node is BaseNode inNode)
                {
                    return outNode.CanConnectTo(outputPort, inputPort, inNode) || inNode.CanConnectTo(inputPort, outputPort, outNode);
                }
                
                return false;
            }).ToList();
        }

        public void ValidateAllNodes()
        {
            if (CurrentSequence == null) return;

            var nodes = graphElements.ToList().OfType<BaseNode>().ToList();
            foreach (var node in nodes) node.SetValidationErrors(null);

            var seqNode = nodes.OfType<SequenceNode>().FirstOrDefault();
            if (seqNode != null)
            {
                seqNode.TraverseAndValidate(null, 0);
            }
        }
    }
}