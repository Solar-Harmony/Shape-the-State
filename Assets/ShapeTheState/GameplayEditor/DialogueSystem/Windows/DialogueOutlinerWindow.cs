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
    public class DialogueOutlinerWindow : EditorWindow
    {
        private DialogueSequenceSO _selectedSequence;

        [MenuItem("Window/Shape the State/Dialogue Outliner")]
        public static void ShowWindow()
        {
            var wnd = GetWindow<DialogueOutlinerWindow>();
            wnd.titleContent = new GUIContent("Dialogue Outliner", EditorGUIUtility.IconContent("d_UnityEditor.HierarchyWindow").image);
        }

        public static void RefreshAll()
        {
            foreach (var wnd in Resources.FindObjectsOfTypeAll<DialogueOutlinerWindow>())
            {
                wnd.RefreshWindow();
            }
        }

        private void OnEnable()
        {
            titleContent = new GUIContent("Dialogue Outliner", EditorGUIUtility.IconContent("d_UnityEditor.HierarchyWindow").image);
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            Undo.undoRedoPerformed += RefreshWindow;
            EditorApplication.projectChanged += RefreshWindow;
            Selection.selectionChanged += OnSelectionChanged;
            
            OnSelectionChanged();
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            Undo.undoRedoPerformed -= RefreshWindow;
            EditorApplication.projectChanged -= RefreshWindow;
            Selection.selectionChanged -= OnSelectionChanged;
        }

        private void OnSelectionChanged()
        {
            if (Selection.activeObject is DialogueSequenceSO seq)
            {
                if (_selectedSequence != seq)
                {
                    _selectedSequence = seq;
                    RefreshWindow();
                }
            }
            else if (_selectedSequence != null)
            {
                _selectedSequence = null;
                RefreshWindow();
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            RefreshWindow();
        }

        private void CreateGUI()
        {
            RefreshWindow();
        }

        public void RefreshWindow()
        {
            rootVisualElement.Clear();

            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ShapeTheState/GameplayEditor/DialogueSystem/DialogueGraph.uss");
            if (styleSheet != null) rootVisualElement.styleSheets.Add(styleSheet);

            var listContainer = new VisualElement { name = "list-container", style = { flexGrow = 1 } };
            rootVisualElement.Add(listContainer);

            var scrollView = new ScrollView(ScrollViewMode.Vertical);
            listContainer.Add(scrollView);

            var header = new VisualElement();
            header.AddToClassList("outliner-header");
            
            header.Add(new Label("Sequence") { style = { width = 200 } });
            header.Q<Label>().AddToClassList("outliner-header-label");
            
            var possibleLabel = new Label("Is Possible?") { style = { flexGrow = 1, width = 150, marginLeft = 5 } };
            possibleLabel.AddToClassList("outliner-header-label");
            header.Add(possibleLabel);
            
            var forceLabel = new Label("Force") { style = { width = 60, marginLeft = 5, unityTextAlign = TextAnchor.MiddleCenter } };
            forceLabel.AddToClassList("outliner-header-label");
            header.Add(forceLabel);
            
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
                var row = new VisualElement();
                row.AddToClassList("outliner-row");
                
                if (_selectedSequence == seq)
                {
                    row.AddToClassList("outliner-row-selected");
                }

                row.RegisterCallback<PointerDownEvent>(evt => {
                    if (evt.clickCount == 1) 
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

                if (seq.Conditions?.Conditions != null)
                {
                    foreach (var condition in seq.Conditions.Conditions)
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
                                failedReasons.Add($"{GetOperatorString(aspectCond.Operator)}{aspectCond.Value} {aspectCond.Aspect.Name}, has {currentValue}");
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
            return aspectCondition.Operator switch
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