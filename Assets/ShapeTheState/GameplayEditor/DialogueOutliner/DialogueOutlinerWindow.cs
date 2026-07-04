using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.World.Conditions;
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
        EditorApplication.projectChanged += BuildUI;
        Selection.selectionChanged += OnSelectionChanged;

        OnSelectionChanged();
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.update -= OnEditorUpdate;
        Undo.undoRedoPerformed -= UpdateStatuses;
        EditorApplication.projectChanged -= BuildUI;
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

        var footer = new VisualElement();
        footer.AddToClassList("outliner-footer");
        var addButton = new Button(() => CreateNewSequence());
        addButton.text = "+ New Sequence";
        addButton.AddToClassList("outliner-add-button");
        footer.Add(addButton);
        listContainer.Add(footer);

        UpdateStatuses();
    }

    private static void CreateNewSequence()
    {
        var folder = "Assets/_ShapeTheStateAssets/Dialogue/Sequences";
        var path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/NewSequence.asset");
        var seq = ScriptableObject.CreateInstance<DialogueSequenceSO>();
        AssetDatabase.CreateAsset(seq, path);
        AssetDatabase.SaveAssets();
        Selection.activeObject = seq;
        EditorGUIUtility.PingObject(seq);
        GetWindow<DialogueOutlinerWindow>().BuildUI();
    }

    public void UpdateStatuses()
    {
        if (!_uiBuilt)
        {
            BuildUI();
            return;
        }

        WorldConditionsService conditionsService = null;
        DialogueHistoryService historyService = null;
        SequencePoolService poolService = null;
        SequenceScheduler scheduler = null;
        if (Application.isPlaying)
        {
            var sceneContext = FindFirstObjectByType<SceneContext>();
            if (sceneContext != null)
            {
                conditionsService = sceneContext.Container.TryResolve<WorldConditionsService>();
                historyService = sceneContext.Container.TryResolve<DialogueHistoryService>();
                poolService = sceneContext.Container.TryResolve<SequencePoolService>();
                scheduler = sceneContext.Container.TryResolve<SequenceScheduler>();
            }
        }

        foreach (var seq in _sequences)
        {
            bool allPassed = true;
            var failedReasons = new List<string>();

            if (seq.Conditions?.Conditions != null && seq.Conditions.Conditions.Count > 0)
            {
                if (conditionsService != null)
                {
                    allPassed = conditionsService.Evaluate(seq.Conditions);

                    if (!allPassed)
                    {
                        foreach (var condition in seq.Conditions.Conditions)
                        {
                            failedReasons.Add(condition.GetType().Name);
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
                if (conditionsService == null)
                {
                    if (seq.Conditions?.Conditions != null && seq.Conditions.Conditions.Count > 0)
                    {
                        var names = seq.Conditions.Conditions.Select(c => c.GetType().Name);
                        statusLabel.text = "Conditions: " + string.Join(", ", names);
                    }
                    else
                    {
                        statusLabel.text = "Edit Mode";
                    }

                    statusLabel.style.color = new Color(0.6f, 0.6f, 0.6f);
                }
                else if (!allPassed)
                {
                    statusLabel.text = "No" + (failedReasons.Count > 0 ? ", " + string.Join(", ", failedReasons) : "");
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
}
