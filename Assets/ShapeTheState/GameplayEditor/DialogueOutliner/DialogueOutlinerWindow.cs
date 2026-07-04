using System;
using System.Collections.Generic;
using System.Linq;
using BandoWare.GameplayTags;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.World;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Gameplay.World.Conditions.Impl;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.GameplayEditor.DialogueOutliner;

public class DialogueOutlinerWindow : EditorWindow
{
    private DialogueSequenceSO _selectedSequence;
    private double _lastRefreshTime;
    private bool _uiBuilt;
    private List<DialogueSequenceSO> _sequences = new();
    private Dictionary<DialogueSequenceSO, Label> _statusLabels = new();
    private Dictionary<DialogueSequenceSO, VisualElement> _rows = new();
    private ScrollView _scrollView;

    [MenuItem("Shape the State/Dialogue Outliner")]
    public static void ShowWindow()
    {
        var wnd = GetWindow<DialogueOutlinerWindow>();
        wnd.titleContent = new GUIContent("Dialogue Outliner", EditorGUIUtility.IconContent("d_UnityEditor.HierarchyWindow").image);
    }

    private void OnEnable()
    {
        titleContent = new GUIContent("Dialogue Outliner", EditorGUIUtility.IconContent("d_UnityEditor.HierarchyWindow").image);
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.update += OnEditorUpdate;
        Undo.undoRedoPerformed += UpdateStatuses;
        EditorApplication.projectChanged += UpdateStatuses;
        Selection.selectionChanged += OnSelectionChanged;

        OnSelectionChanged();
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.update -= OnEditorUpdate;
        Undo.undoRedoPerformed -= UpdateStatuses;
        EditorApplication.projectChanged -= UpdateStatuses;
        Selection.selectionChanged -= OnSelectionChanged;
    }

    private void OnEditorUpdate()
    {
        if (!Application.isPlaying)
            return;

        if (EditorApplication.timeSinceStartup - _lastRefreshTime < 0.5)
            return;

        _lastRefreshTime = EditorApplication.timeSinceStartup;
        UpdateStatuses();
    }

    private void OnSelectionChanged()
    {
        if (Selection.activeObject is DialogueSequenceSO seq)
        {
            if (_selectedSequence != seq)
            {
                _selectedSequence = seq;
                UpdateStatuses();
            }
        }
        else if (_selectedSequence != null)
        {
            _selectedSequence = null;
            UpdateStatuses();
        }
    }

    private void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        UpdateStatuses();
    }

    private void CreateGUI()
    {
        BuildUI();
    }

    private void BuildUI()
    {
        _uiBuilt = true;
        _sequences.Clear();
        _statusLabels.Clear();
        _rows.Clear();
        rootVisualElement.Clear();

        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ShapeTheState/GameplayEditor/DialogueOutliner/DialogueOutliner.uss");
        Debug.Assert(styleSheet);
        rootVisualElement.styleSheets.Add(styleSheet);

        var listContainer = new VisualElement { name = "list-container", style = { flexGrow = 1 } };
        rootVisualElement.Add(listContainer);

        _scrollView = new ScrollView(ScrollViewMode.Vertical);
        listContainer.Add(_scrollView);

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

        _scrollView.Add(header);

        var sequenceGuids = AssetDatabase.FindAssets("t:DialogueSequenceSO");
        _sequences = sequenceGuids
            .Select(guid => AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(seq => seq != null)
            .OrderBy(seq => seq.name)
            .ToList();

        foreach (var seq in _sequences)
        {
            var row = new VisualElement();
            row.AddToClassList("outliner-row");

            if (_selectedSequence == seq)
            {
                row.AddToClassList("outliner-row-selected");
            }

            row.RegisterCallback<PointerDownEvent>(evt =>
            {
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

            var statusContainer = new VisualElement { style = { flexGrow = 1, width = 150, marginLeft = 5, flexDirection = FlexDirection.Row, alignItems = Align.Center } };
            var statusLabel = new Label();
            statusLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            statusLabel.style.whiteSpace = WhiteSpace.Normal;
            statusLabel.style.flexShrink = 1;
            statusContainer.Add(statusLabel);
            row.Add(statusContainer);

            _statusLabels[seq] = statusLabel;

            var toggleContainer = new VisualElement { style = { width = 60, marginLeft = 5, alignItems = Align.Center, justifyContent = Justify.Center } };
            var toggle = new Toggle();
#if UNITY_EDITOR
            toggle.value = SequencePoolService.DebugOverrideSequences.Contains(seq);
            toggle.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                    SequencePoolService.DebugOverrideSequences.Add(seq);
                else
                    SequencePoolService.DebugOverrideSequences.Remove(seq);
            });
#endif
            toggleContainer.Add(toggle);
            row.Add(toggleContainer);

            _scrollView.Add(row);
            _rows[seq] = row;
        }

        UpdateStatuses();
    }

    public void UpdateStatuses()
    {
        if (!_uiBuilt)
        {
            BuildUI();
            return;
        }

        WorldAttributesService attributesService = null;
        DialogueHistoryService historyService = null;
        DayNightCycleController calendar = null;
        WorldTagsService tagsService = null;
        SequencePoolService poolService = null;
        SequenceScheduler scheduler = null;
        if (Application.isPlaying)
        {
            var sceneContext = FindFirstObjectByType<SceneContext>();
            if (sceneContext != null)
            {
                attributesService = sceneContext.Container.TryResolve<WorldAttributesService>();
                historyService = sceneContext.Container.TryResolve<DialogueHistoryService>();
                calendar = sceneContext.Container.TryResolve<DayNightCycleController>();
                tagsService = sceneContext.Container.TryResolve<WorldTagsService>();
                poolService = sceneContext.Container.TryResolve<SequencePoolService>();
                scheduler = sceneContext.Container.TryResolve<SequenceScheduler>();
            }
        }

        foreach (var seq in _sequences)
        {
            bool allPassed = true;
            List<string> failedReasons = new List<string>();

            if (seq.Conditions?.Conditions != null)
            {
                foreach (var condition in seq.Conditions.Conditions)
                {
                    if (condition is AspectValueConditionSpec aspectCond)
                    {
                        if (aspectCond.Aspect == null) continue;

                        int currentValue = aspectCond.Aspect.StartingValue;
                        if (attributesService != null && attributesService.Aspects != null && attributesService.Aspects.TryGetValue(aspectCond.Aspect, out var kingdomAspect))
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
                    else if (condition is SequenceCountConditionSpec seqCountCond)
                    {
                        if (seqCountCond.Sequence == null) continue;

                        int count;
                        int lastPlayedDay;
                        int currentDay;

                        if (historyService != null && calendar != null)
                        {
                            count = historyService.GetPlayCount(seqCountCond.Sequence);
                            lastPlayedDay = historyService.GetLastPlayedDay(seqCountCond.Sequence);
                            currentDay = calendar.CurrentDay;
                        }
                        else
                        {
                            count = 0;
                            lastPlayedDay = 0;
                            currentDay = 1;
                        }

                        bool passed = WorldConditionsService.EvaluateComparison(count, seqCountCond.Operator, seqCountCond.Value);

                        if (passed && seqCountCond.DaysSincePlayed > 0)
                        {
                            passed = currentDay - lastPlayedDay >= seqCountCond.DaysSincePlayed;
                        }

                        if (!passed)
                        {
                            allPassed = false;
                            failedReasons.Add($"played \"{seqCountCond.Sequence.name}\" {count} times, need {GetOperatorString(seqCountCond.Operator)}{seqCountCond.Value}");
                        }
                    }
                    else if (condition is TagsConditionSpec tagsCond)
                    {
                        var currentTags = tagsService?.Tags ?? new GameplayTagContainer();
                        bool passed = currentTags.HasAll(tagsCond.IncludedTags) && !currentTags.HasAny(tagsCond.ExcludedTags);

                        if (!passed)
                        {
                            allPassed = false;
                            failedReasons.Add("tags don't match");
                        }
                    }
                }
            }

            if (!seq.Repeatable && historyService != null && historyService.GetPlayCount(seq) > 0)
            {
                allPassed = false;
                failedReasons.Add("already played (non-repeatable)");
            }

            if (_statusLabels.TryGetValue(seq, out var statusLabel))
            {
                if (!allPassed)
                {
                    statusLabel.text = "No, " + string.Join(", ", failedReasons);
                    statusLabel.style.color = new Color(0.8f, 0.2f, 0.2f);
                }
                else
                {
                    int scheduledDay = scheduler?.GetScheduledDay(seq) ?? -1;
                    int reEnableDay = scheduler?.GetReEnableDay(seq) ?? -1;
                    bool available = poolService?.IsAvailable(seq) ?? false;

                    if (scheduledDay >= 0)
                    {
                        statusLabel.text = available ? $"Yes, Day {scheduledDay}" : $"Scheduled Day {scheduledDay}";
                        statusLabel.style.color = new Color(0.8f, 0.8f, 0.2f);
                    }
                    else if (reEnableDay >= 0)
                    {
                        statusLabel.text = $"Re-enables Day {reEnableDay}";
                        statusLabel.style.color = new Color(0.8f, 0.8f, 0.2f);
                    }
                    else if (available)
                    {
                        statusLabel.text = "Yes";
                        statusLabel.style.color = new Color(0.2f, 0.8f, 0.2f);
                    }
                    else
                    {
                        statusLabel.text = "No, not in pool";
                        statusLabel.style.color = new Color(0.8f, 0.2f, 0.2f);
                    }
                }
            }

            if (_rows.TryGetValue(seq, out var row))
            {
                if (_selectedSequence == seq)
                    row.AddToClassList("outliner-row-selected");
                else
                    row.RemoveFromClassList("outliner-row-selected");
            }
        }
    }

    private bool EvaluateAspectCondition(AspectValueConditionSpec aspectCondition, int currentVal)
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
            ComparisonOperator.NotEqual => "\u2260",
            ComparisonOperator.LessThan => "<",
            ComparisonOperator.GreaterThan => ">",
            ComparisonOperator.LessThanOrEqual => "\u2264",
            ComparisonOperator.GreaterThanOrEqual => "\u2265",
            _ => "?"
        };
    }
}
