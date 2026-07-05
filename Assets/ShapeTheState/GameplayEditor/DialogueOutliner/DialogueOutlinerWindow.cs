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
    private class SequenceItem
    {
        public DialogueSequenceSO Sequence;
        public string StatusText = "Edit Mode";
        public Color StatusColor = new(0.6f, 0.6f, 0.6f);
        public bool ForceEnabled;
    }

    private DialogueSequenceSO _selectedSequence;
    private double _lastRefreshTime;
    private bool _uiBuilt;
    private bool _isUpdatingSelection;

    private MultiColumnListView _listView;
    private List<SequenceItem> _items = new();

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
        if (_isUpdatingSelection)
            return;

        if (Selection.activeObject is DialogueSequenceSO seq)
        {
            if (_selectedSequence != seq)
            {
                _selectedSequence = seq;
                SelectItemForSequence(seq);
                UpdateStatuses();
            }
        }
        else if (_selectedSequence != null)
        {
            _selectedSequence = null;
            if (_listView != null)
            {
                _isUpdatingSelection = true;
                _listView.ClearSelection();
                _isUpdatingSelection = false;
            }
            UpdateStatuses();
        }
    }

    private void SelectItemForSequence(DialogueSequenceSO seq)
    {
        if (_listView == null)
            return;

        int index = _items.FindIndex(i => i.Sequence == seq);
        if (index < 0)
            return;

        _isUpdatingSelection = true;
        _listView.SetSelection(index);
        _isUpdatingSelection = false;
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
        _items.Clear();
        rootVisualElement.Clear();

        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ShapeTheState/GameplayEditor/DialogueOutliner/DialogueOutliner.uss");
        Debug.Assert(styleSheet);
        rootVisualElement.styleSheets.Add(styleSheet);

        var container = new VisualElement { name = "list-container", style = { flexGrow = 1 } };
        rootVisualElement.Add(container);

        _listView = new MultiColumnListView
        {
            reorderable = false
        };
        _listView.AddToClassList("sequences-table");
        
        _listView.columns.Add(new Column { name = "Sequence", title = "Sequence", width = 200, makeCell = MakeNameCell, bindCell = BindNameCell });
        _listView.columns.Add(new Column { name = "Status", title = "Is Possible?", width = 0, stretchable = true, makeCell = MakeStatusCell, bindCell = BindStatusCell });
        _listView.columns.Add(new Column { name = "Force", title = "Force", width = 50, makeCell = MakeForceCell, bindCell = BindForceCell });

        _listView.selectionChanged += OnListViewSelectionChanged;
        _listView.selectionType = SelectionType.Single;

        var sequenceGuids = AssetDatabase.FindAssets("t:DialogueSequenceSO");
        var sequences = sequenceGuids
            .Select(guid => AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(seq => seq != null)
            .OrderBy(seq => seq.name)
            .ToList();

        foreach (var seq in sequences)
        {
            _items.Add(new SequenceItem
            {
                Sequence = seq,
#if UNITY_EDITOR
                ForceEnabled = SequencePoolService.DebugOverrideSequences.Contains(seq)
#endif
            });
        }

        _listView.itemsSource = _items;

        container.Add(_listView);

        var footer = new VisualElement();
        footer.AddToClassList("outliner-footer");
        var addButton = new Button(() => CreateNewSequence());
        addButton.text = "+ New Sequence";
        addButton.AddToClassList("outliner-add-button");
        footer.Add(addButton);
        container.Add(footer);

        if (_selectedSequence != null)
            SelectItemForSequence(_selectedSequence);

        UpdateStatuses();
    }

    private void OnListViewSelectionChanged(IEnumerable<object> selectedItems)
    {
        if (_isUpdatingSelection)
            return;

        var item = selectedItems.FirstOrDefault() as SequenceItem;
        if (item == null)
            return;

        _isUpdatingSelection = true;
        _selectedSequence = item.Sequence;
        Selection.activeObject = item.Sequence;
        EditorGUIUtility.PingObject(item.Sequence);
        _isUpdatingSelection = false;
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

        foreach (var item in _items)
        {
            var seq = item.Sequence;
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

            if (conditionsService == null)
            {
                if (seq.Conditions?.Conditions != null && seq.Conditions.Conditions.Count > 0)
                {
                    var names = seq.Conditions.Conditions.Select(c => c.GetType().Name);
                    item.StatusText = "Conditions: " + string.Join(", ", names);
                }
                else
                {
                    item.StatusText = "Edit Mode";
                }

                item.StatusColor = new Color(0.6f, 0.6f, 0.6f);
            }
            else if (!allPassed)
            {
                item.StatusText = "No" + (failedReasons.Count > 0 ? ", " + string.Join(", ", failedReasons) : "");
                item.StatusColor = new Color(0.8f, 0.2f, 0.2f);
            }
            else
            {
                int scheduledDay = scheduler?.GetScheduledDay(seq) ?? -1;
                int reEnableDay = scheduler?.GetReEnableDay(seq) ?? -1;
                bool available = poolService?.IsAvailable(seq) ?? false;

                if (scheduledDay >= 0)
                {
                    item.StatusText = available ? $"Yes, Day {scheduledDay}" : $"Scheduled Day {scheduledDay}";
                    item.StatusColor = new Color(0.8f, 0.8f, 0.2f);
                }
                else if (reEnableDay >= 0)
                {
                    item.StatusText = $"Re-enables Day {reEnableDay}";
                    item.StatusColor = new Color(0.8f, 0.8f, 0.2f);
                }
                else if (available)
                {
                    item.StatusText = "Yes";
                    item.StatusColor = new Color(0.2f, 0.8f, 0.2f);
                }
                else
                {
                    item.StatusText = "No, not in pool";
                    item.StatusColor = new Color(0.8f, 0.2f, 0.2f);
                }
            }
        }

        _listView.RefreshItems();
    }

    // Cell factories

    private static VisualElement MakeNameCell()
    {
        var label = new Label();
        label.AddToClassList("cell-contents");
        return label;
    }

    private void BindNameCell(VisualElement element, int index)
    {
        ((Label)element).text = _items[index].Sequence.name;
    }

    private static VisualElement MakeStatusCell()
    {
        var label = new Label();
        label.AddToClassList("cell-contents");
        return label;
    }

    private void BindStatusCell(VisualElement element, int index)
    {
        var label = (Label)element;
        var item = _items[index];
        label.text = item.StatusText;
        label.style.color = new StyleColor(item.StatusColor);
    }

    private VisualElement MakeForceCell()
    {
        var toggle = new Toggle();
        toggle.AddToClassList("cell-contents");
        toggle.AddToClassList("force-toggle");
        return toggle;
    }

    private void BindForceCell(VisualElement element, int index)
    {
        var toggle = (Toggle)element;
        var item = _items[index];
        toggle.userData = item;
        toggle.SetValueWithoutNotify(item.ForceEnabled);
        toggle.UnregisterValueChangedCallback(OnForceToggleChanged);
        toggle.RegisterValueChangedCallback(OnForceToggleChanged);
    }

    private static void OnForceToggleChanged(ChangeEvent<bool> evt)
    {
        var toggle = (Toggle)evt.currentTarget;
        var item = (SequenceItem)toggle.userData;
        item.ForceEnabled = evt.newValue;

#if UNITY_EDITOR
        if (evt.newValue)
            SequencePoolService.DebugOverrideSequences.Add(item.Sequence);
        else
            SequencePoolService.DebugOverrideSequences.Remove(item.Sequence);
#endif
    }
}
