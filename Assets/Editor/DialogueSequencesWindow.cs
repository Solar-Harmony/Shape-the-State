using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Kingdom;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.Editor
{
    public class DialogueSequencesWindow : EditorWindow
    {
        private DialogueGraphView _graphView;
        [SerializeField] private Vector3 _graphViewPosition = Vector3.zero;
        [SerializeField] private Vector3 _graphViewScale = Vector3.one;
        [SerializeField] private bool _listCollapsed;
        private bool _refreshRequested;
        private double _lastRefreshTime;
        private const double RefreshCooldown = 0.5;

        [MenuItem("Window/Shape the State/Dialogue Sequences")]
        public static void ShowWindow()
        {
            var wnd = GetWindow<DialogueSequencesWindow>();
            wnd.titleContent = new GUIContent("Dialogue Sequences");
        }

        private void CreateGUI()
        {
            RefreshWindow();
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            Undo.undoRedoPerformed += RequestRefresh;
            EditorApplication.projectChanged += RequestRefresh;
            Undo.postprocessModifications += OnPostprocessModifications;
            EditorApplication.update += OnUpdate;
        }

        private void OnDisable()
        {
            if (_graphView != null)
            {
                _graphViewPosition = _graphView.viewTransform.position;
                _graphViewScale = _graphView.viewTransform.scale;
            }
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            Undo.undoRedoPerformed -= RequestRefresh;
            EditorApplication.projectChanged -= RequestRefresh;
            Undo.postprocessModifications -= OnPostprocessModifications;
            EditorApplication.update -= OnUpdate;
        }

        private void OnUpdate()
        {
            if (_refreshRequested && EditorApplication.timeSinceStartup - _lastRefreshTime > RefreshCooldown)
            {
                _refreshRequested = false;
                _lastRefreshTime = EditorApplication.timeSinceStartup;
                RefreshWindow();
            }
        }

        private void RequestRefresh() => _refreshRequested = true;

        private UndoPropertyModification[] OnPostprocessModifications(UndoPropertyModification[] modifications)
        {
            foreach (var mod in modifications)
            {
                if (mod.currentValue.target is DialogueSequenceSO)
                {
                    RequestRefresh();
                    break;
                }
            }
            return modifications;
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            RequestRefresh();
        }

        private void RefreshWindow()
        {
            var container = rootVisualElement.Q<VisualElement>("main-container");
            if (container == null)
            {
                rootVisualElement.Clear();
                container = new VisualElement { name = "main-container", style = { flexDirection = FlexDirection.Row, flexGrow = 1 } };
                rootVisualElement.Add(container);

                var leftPane = new VisualElement { name = "graph-pane", style = { flexGrow = 1 } };
                container.Add(leftPane);

                var rightPane = new VisualElement { name = "list-pane", style = { width = 450, borderLeftWidth = 1, borderLeftColor = Color.gray } };
                rightPane.style.display = _listCollapsed ? DisplayStyle.None : DisplayStyle.Flex;
                container.Add(rightPane);

                var leftTopBar = new VisualElement { style = { flexDirection = FlexDirection.Row, paddingBottom = 5, paddingTop = 5, paddingLeft = 5, borderBottomWidth = 1, borderBottomColor = Color.gray } };
                leftTopBar.Add(new Button(RefreshWindow) { text = "Refresh" });
                leftTopBar.Add(new Button(() => {
                    _listCollapsed = !_listCollapsed;
                    var rp = rootVisualElement.Q<VisualElement>("list-pane");
                    if (rp != null) rp.style.display = _listCollapsed ? DisplayStyle.None : DisplayStyle.Flex;
                }) { text = "Toggle List" });
                leftPane.Add(leftTopBar);

                _graphView = new DialogueGraphView(this);
                _graphView.viewTransform.position = _graphViewPosition;
                _graphView.viewTransform.scale = _graphViewScale;
                _graphView.OnRequestRefresh = RequestRefresh;
                leftPane.Add(_graphView);
            }

            // Save camera state before refresh
            _graphViewPosition = _graphView.viewTransform.position;
            _graphViewScale = _graphView.viewTransform.scale;

            var rightPaneEl = container.Q<VisualElement>("list-pane");
            rightPaneEl.Clear();
            rightPaneEl.style.display = _listCollapsed ? DisplayStyle.None : DisplayStyle.Flex;

            var scrollView = new ScrollView(ScrollViewMode.Vertical);
            rightPaneEl.Add(scrollView);

            // Table Header
            var header = new VisualElement { style = { flexDirection = FlexDirection.Row, backgroundColor = new Color(0.15f, 0.15f, 0.15f), borderBottomWidth = 1, borderBottomColor = Color.gray, paddingLeft = 5 } };
            header.Add(new Label("Sequence") { style = { width = 200, unityFontStyleAndWeight = FontStyle.Bold } });
            header.Add(new Label("Is Possible?") { style = { width = 250, unityFontStyleAndWeight = FontStyle.Bold, marginLeft = 5 } });
            header.Add(new Label("Force") { style = { width = 50, unityFontStyleAndWeight = FontStyle.Bold, marginLeft = 5 } });
            scrollView.Add(header);

            var sequenceGuids = AssetDatabase.FindAssets("t:DialogueSequenceSO");
            var sequences = sequenceGuids
                .Select(guid => AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(seq => seq != null)
                .OrderBy(seq => seq.name)
                .ToList();

            KingdomAspectsService aspectsService = null;
            if (Application.isPlaying)
            {
                var sceneContext = FindFirstObjectByType<SceneContext>();
                if (sceneContext != null)
                {
                    aspectsService = sceneContext.Container.TryResolve<KingdomAspectsService>();
                }
            }

            foreach (var seq in sequences)
            {
                var row = new VisualElement { style = { flexDirection = FlexDirection.Row, paddingBottom = 5, paddingTop = 5, paddingLeft = 5, borderBottomWidth = 1, borderBottomColor = new Color(0.2f, 0.2f, 0.2f), alignItems = Align.Center } };
                
                var linkBtn = new Label(seq.name) { style = { width = 200 } };
                linkBtn.AddToClassList("ellipsis-text");
                linkBtn.AddToClassList("interactive-label");
                linkBtn.RegisterCallback<PointerDownEvent>(evt => {
                    if (evt.clickCount == 1) _graphView.FocusSequence(seq);
                    else if (evt.clickCount == 2)
                    {
                        Selection.activeObject = seq;
                        EditorGUIUtility.PingObject(seq);
                        EditorUtility.FocusProjectWindow();
                    }
                });
                row.Add(linkBtn);

                bool allPassed = true;
                List<string> failedReasons = new List<string>();

                if (seq.Conditions != null)
                {
                    foreach (var condition in seq.Conditions)
                    {
                        if (condition is AspectCondition aspectCond)
                        {
                            if (aspectCond.Aspect == null) continue;

                            int currentValue = aspectCond.Aspect.StartingValue;
                            if (aspectsService != null && aspectsService.Aspects != null && aspectsService.Aspects.TryGetValue(aspectCond.Aspect, out var kingdomAspect))
                            {
                                currentValue = kingdomAspect.Value;
                            }

                            bool passed = EvaluateAspectCondition(aspectCond, currentValue);
                            if (!passed)
                            {
                                allPassed = false;
                                failedReasons.Add($"{GetOperatorString(aspectCond.ComparisonOperator)}{aspectCond.Value} {aspectCond.Aspect.Name}, has {currentValue}");
                            }
                        }
                    }
                }

                var statusContainer = new VisualElement { style = { width = 250, marginLeft = 5, flexDirection = FlexDirection.Row, alignItems = Align.Center } };
                var statusLabel = new Label();
                statusLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
                statusLabel.style.whiteSpace = WhiteSpace.Normal;
                statusLabel.style.flexShrink = 1;

                if (allPassed)
                {
                    statusLabel.text = "Yes";
                    statusLabel.style.color = new Color(0.2f, 0.8f, 0.2f);
                }
                else
                {
                    statusLabel.text = "No, " + string.Join(", ", failedReasons);
                    statusLabel.style.color = new Color(0.8f, 0.2f, 0.2f);
                }
                statusContainer.Add(statusLabel);
                row.Add(statusContainer);

                var toggle = new Toggle();
                toggle.style.width = 50;
                toggle.style.marginLeft = 5;
#if UNITY_EDITOR
                toggle.value = GameDayCycleController.DebugOverrideSequences.Contains(seq);
                toggle.RegisterValueChangedCallback(evt => {
                    if (evt.newValue)
                        GameDayCycleController.DebugOverrideSequences.Add(seq);
                    else
                        GameDayCycleController.DebugOverrideSequences.Remove(seq);
                });
#endif
                row.Add(toggle);

                scrollView.Add(row);
            }

            _graphView.Populate(sequences);
        }

        private bool EvaluateAspectCondition(AspectCondition aspectCondition, int currentVal)
        {
            return aspectCondition.ComparisonOperator switch
            {
                ComparisonOperator.Equal => currentVal == aspectCondition.Value,
                ComparisonOperator.NotEqual => currentVal != aspectCondition.Value,
                ComparisonOperator.LessThan => currentVal < aspectCondition.Value,
                ComparisonOperator.GreaterThan => currentVal > aspectCondition.Value,
                ComparisonOperator.LessThanOrEqual => currentVal <= aspectCondition.Value,
                ComparisonOperator.GreaterThanOrEqual => currentVal >= aspectCondition.Value,
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        private string GetOperatorString(ComparisonOperator op)
        {
            return op switch
            {
                ComparisonOperator.Equal => "=",
                ComparisonOperator.NotEqual => "≠",
                ComparisonOperator.LessThan => "<",
                ComparisonOperator.GreaterThan => ">",
                ComparisonOperator.LessThanOrEqual => "≤",
                ComparisonOperator.GreaterThanOrEqual => "≥",
                _ => "?"
            };
        }
    }
}
