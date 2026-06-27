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
using ShapeTheState.Editor.DialogueSystem;

namespace ShapeTheState.Editor
{
    public class DialogueSequencesWindow : EditorWindow
    {
        private DialogueGraphView _graphView;
        [SerializeField] private Vector3 _graphViewPosition = Vector3.zero;
        [SerializeField] private Vector3 _graphViewScale = Vector3.one;
        [SerializeField] private bool _listCollapsed;
        private DialogueSequenceSO _selectedSequence;
        
        private bool _refreshRequested;
        private double _lastRefreshTime;
        private double _ignoreRefreshesUntilTime;
        private const double RefreshCooldown = 0.5;

        public void IgnoreRefreshes(float duration)
        {
            _ignoreRefreshesUntilTime = EditorApplication.timeSinceStartup + duration;
        }

        public void RefreshListOnly()
        {
            var rightPaneEl = rootVisualElement.Q<VisualElement>("list-pane");
            if (rightPaneEl != null)
            {
                var state = _listCollapsed;
                _listCollapsed = false; 
                PopulateList(rightPaneEl);
                _listCollapsed = state;
            }
        }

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
                _graphViewPosition = (Vector3)_graphView.contentViewContainer.resolvedStyle.translate;
                _graphViewScale = _graphView.contentViewContainer.resolvedStyle.scale.value;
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

        private void RequestRefresh()
        {
            if (EditorApplication.timeSinceStartup < _ignoreRefreshesUntilTime) return;
            _refreshRequested = true;
        }

        private UndoPropertyModification[] OnPostprocessModifications(UndoPropertyModification[] modifications)
        {
            foreach (var mod in modifications)
            {
                if (mod.currentValue.target is DialogueSequenceSO && mod.currentValue.target == _selectedSequence)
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
                
                leftTopBar.Add(new Button(() => {
                    CreateNewSequenceAsset();
                }) { text = "New Sequence" });

                leftTopBar.Add(new Button(RefreshWindow) { text = "Refresh" });
                leftTopBar.Add(new Button(() => {
                    _listCollapsed = !_listCollapsed;
                    var rp = rootVisualElement.Q<VisualElement>("list-pane");
                    if (rp != null) rp.style.display = _listCollapsed ? DisplayStyle.None : DisplayStyle.Flex;
                }) { text = "Toggle List" });
                leftPane.Add(leftTopBar);

                _graphView = new DialogueGraphView(this);
                _graphView.contentViewContainer.style.translate = new Translate(_graphViewPosition.x, _graphViewPosition.y, _graphViewPosition.z);
                _graphView.contentViewContainer.style.scale = new Scale(_graphViewScale);
                _graphView.OnRequestRefresh = RequestRefresh;
                leftPane.Add(_graphView);
            }

            if (_graphView != null)
            {
                _graphViewPosition = (Vector3)_graphView.contentViewContainer.resolvedStyle.translate;
                _graphViewScale = _graphView.contentViewContainer.resolvedStyle.scale.value;
            }

            var rightPaneEl = container.Q<VisualElement>("list-pane");
            PopulateList(rightPaneEl);

            if (_selectedSequence != null)
            {
                _graphView.Populate(_selectedSequence);
            }
            else
            {
                _graphView.Populate(null);
            }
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
            
            _selectedSequence = seq;
            RefreshWindow();
            
            rootVisualElement.schedule.Execute(() => {
                _graphView.AutoFormat();
            }).StartingIn(600);
        }

        private void PopulateList(VisualElement rightPaneEl)
        {
            rightPaneEl.Clear();
            rightPaneEl.style.display = _listCollapsed ? DisplayStyle.None : DisplayStyle.Flex;

            var scrollView = new ScrollView(ScrollViewMode.Vertical);
            rightPaneEl.Add(scrollView);

            var header = new VisualElement { style = { flexDirection = FlexDirection.Row, backgroundColor = new Color(0.15f, 0.15f, 0.15f), borderBottomWidth = 1, borderBottomColor = Color.gray, paddingLeft = 5, paddingTop = 5, paddingBottom = 5 } };
            header.Add(new Label("Sequence") { style = { width = 200, unityFontStyleAndWeight = FontStyle.Bold } });
            header.Add(new Label("Is Possible?") { style = { flexGrow = 1, width = 150, unityFontStyleAndWeight = FontStyle.Bold, marginLeft = 5 } });
            header.Add(new Label("Force") { style = { width = 60, unityFontStyleAndWeight = FontStyle.Bold, marginLeft = 5, unityTextAlign = TextAnchor.MiddleCenter } });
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
                
                if (_selectedSequence == seq)
                {
                    row.style.backgroundColor = new Color(0.3f, 0.4f, 0.5f);
                }

                row.RegisterCallback<PointerEnterEvent>(evt => { if (_selectedSequence != seq) row.style.backgroundColor = new Color(0.25f, 0.25f, 0.25f); });
                row.RegisterCallback<PointerLeaveEvent>(evt => { if (_selectedSequence != seq) row.style.backgroundColor = Color.clear; });
                row.RegisterCallback<PointerDownEvent>(evt => {
                    if (evt.clickCount == 1) 
                    {
                        _selectedSequence = seq;
                        RefreshWindow();
                    }
                    else if (evt.clickCount == 2)
                    {
                        Selection.activeObject = seq;
                        EditorGUIUtility.PingObject(seq);
                        EditorUtility.FocusProjectWindow();
                    }
                });
                
                var linkBtn = new Label(seq.name) { style = { width = 200 } };
                linkBtn.AddToClassList("ellipsis-text");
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

                var statusContainer = new VisualElement { style = { flexGrow = 1, width = 150, marginLeft = 5, flexDirection = FlexDirection.Row, alignItems = Align.Center } };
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

                var toggleContainer = new VisualElement { style = { width = 60, marginLeft = 5, alignItems = Align.Center, justifyContent = Justify.Center } };
                var toggle = new Toggle();
#if UNITY_EDITOR
                toggle.value = GameDayCycleController.DebugOverrideSequences.Contains(seq);
                toggle.RegisterValueChangedCallback(evt => {
                    if (evt.newValue)
                        GameDayCycleController.DebugOverrideSequences.Add(seq);
                    else
                        GameDayCycleController.DebugOverrideSequences.Remove(seq);
                });
#endif
                toggleContainer.Add(toggle);
                row.Add(toggleContainer);

                scrollView.Add(row);
            }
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