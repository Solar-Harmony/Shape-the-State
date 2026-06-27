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
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            RefreshWindow();
        }

        private void RefreshWindow()
        {
            rootVisualElement.Clear();

            var splitView = new TwoPaneSplitView(0, 300, TwoPaneSplitViewOrientation.Vertical);
            splitView.style.flexGrow = 1;
            rootVisualElement.Add(splitView);

            var topPane = new VisualElement();
            splitView.Add(topPane);

            var bottomPane = new VisualElement();
            splitView.Add(bottomPane);

            var scrollView = new ScrollView(ScrollViewMode.Vertical);
            topPane.Add(scrollView);

            var topBar = new VisualElement { style = { flexDirection = FlexDirection.Row, paddingBottom = 10, paddingTop = 10, paddingLeft = 5, borderBottomWidth = 1, borderBottomColor = Color.gray } };
            var refreshButton = new Button(RefreshWindow) { text = "Refresh" };
            topBar.Add(refreshButton);
            topPane.Insert(0, topBar);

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
                
                var toggle = new Toggle("Force");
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

                var linkBtn = new Button(() => {
                    Selection.activeObject = seq;
                    EditorGUIUtility.PingObject(seq);
                }) { text = seq.name, style = { width = 200, unityTextAlign = TextAnchor.MiddleLeft } };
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
                                failedReasons.Add($"Failed: {aspectCond.Aspect.Name} {GetOperatorString(aspectCond.ComparisonOperator)} {aspectCond.Value} (Current: {currentValue})");
                            }
                        }
                    }
                }

                var statusLabel = new Label();
                statusLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
                statusLabel.style.whiteSpace = WhiteSpace.Normal;
                statusLabel.style.flexShrink = 1;

                if (allPassed)
                {
                    statusLabel.text = "Possible";
                    statusLabel.style.color = new Color(0.2f, 0.8f, 0.2f);
                }
                else
                {
                    statusLabel.text = string.Join("\n", failedReasons);
                    statusLabel.style.color = new Color(0.8f, 0.2f, 0.2f);
                }

                row.Add(statusLabel);
                scrollView.Add(row);
            }

            var graphView = new DialogueGraphView(this);
            graphView.OnRequestRefresh = RefreshWindow;
            bottomPane.Add(graphView);
            graphView.Populate(sequences);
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
