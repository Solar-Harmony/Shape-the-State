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
    // ── Status system ────────────────────────────────────────────────

    public enum OutlinerStatus
    {
        EditMode,
        Playing,
        Available,
        Scheduled,
        FailedOnSchedule,
        ConditionsUnmet,
        PendingEnable,
        Disabled
    }

    public sealed class SequenceStatus(OutlinerStatus type, string text, Color color, int? day = null, bool hasConditionDetails = false)
    {
        public OutlinerStatus Type => type;
        public string Text => text;
        public Color Color => color;
        public int? Day => day;
        public bool HasConditionDetails => hasConditionDetails;

        private static readonly Color Green    = new(0.25f, 0.80f, 0.25f);
        private static readonly Color Cyan     = new(0.25f, 0.80f, 0.85f);
        private static readonly Color Amber    = new(0.85f, 0.75f, 0.20f);
        private static readonly Color Red      = new(0.85f, 0.20f, 0.20f);
        private static readonly Color Gray     = new(0.50f, 0.50f, 0.50f);
        private static readonly Color EditGray = new(0.55f, 0.55f, 0.55f);

        public static SequenceStatus EditMode(string hint) => new(OutlinerStatus.EditMode, hint, EditGray);
        public static SequenceStatus Playing()          => new(OutlinerStatus.Playing, "Playing", Cyan);
        public static SequenceStatus Available()        => new(OutlinerStatus.Available, "Available", Green);
        public static SequenceStatus Scheduled(int d)   => new(OutlinerStatus.Scheduled, $"Day {d}", Amber, day: d);
        public static SequenceStatus FailedOnSchedule() => new(OutlinerStatus.FailedOnSchedule, "Blocked (schedule)", Red, hasConditionDetails: true);
        public static SequenceStatus ConditionsUnmet()  => new(OutlinerStatus.ConditionsUnmet, "Unmet", Red, hasConditionDetails: true);
        public static SequenceStatus PendingEnable(int d) => new(OutlinerStatus.PendingEnable, $"Re-enables Day {d}", Amber, day: d);
        public static SequenceStatus Disabled()         => new(OutlinerStatus.Disabled, "Disabled", Gray);
    }

    private static SequenceStatus ComputeStatus(
        DialogueSequenceSO seq,
        WorldConditionsService conditions,
        DialogueHistoryService history,
        SequencePoolService pool,
        SequenceScheduler scheduler,
        DialogueService dialogue,
        DayNightCycleController calendar)
    {
        if (conditions == null)
        {
            bool hasConds = seq.Conditions?.Conditions is { Count: > 0 };
            string hint = hasConds
                ? "Edit Mode  ·  " + string.Join(", ", seq.Conditions.Conditions.Select(c => c.GetType().Name))
                : "Edit Mode";
            return SequenceStatus.EditMode(hint);
        }

        int today = calendar.CurrentDay;
        int scheduledDay = scheduler.GetScheduledDay(seq);
        int reEnableDay = scheduler.GetReEnableDay(seq);
        bool inPool = pool.IsAvailable(seq);
        bool anyConditions = seq.Conditions?.Conditions is { Count: > 0 };
        bool condPass = anyConditions ? conditions.Evaluate(seq.Conditions) : true;
        bool playedToday = history.GetLastPlayedDay(seq) == today && history.GetPlayCount(seq) > 0;

        if (dialogue.CurrentSequence == seq)
            return SequenceStatus.Playing();

        if (playedToday)
        {
            if (!seq.Repeatable)
                return SequenceStatus.Disabled();

            if (reEnableDay > today)
                return SequenceStatus.PendingEnable(reEnableDay);

            if (inPool)
                return SequenceStatus.Available();

            // Repeatable but not in pool and not scheduled to re-enable - unexpected
            return SequenceStatus.Disabled();
        }

        if (scheduledDay == today)
        {
            if (condPass && inPool)   return SequenceStatus.Available();
            if (!condPass)            return SequenceStatus.FailedOnSchedule();
            return SequenceStatus.Scheduled(today);
        }

        if (scheduledDay > today)
            return SequenceStatus.Scheduled(scheduledDay);

        if (reEnableDay > today)
            return SequenceStatus.PendingEnable(reEnableDay);

        if (!seq.Repeatable && history.GetPlayCount(seq) > 0)
            return SequenceStatus.Disabled();

        if (!condPass)
            return SequenceStatus.ConditionsUnmet();

        if (inPool)
            return SequenceStatus.Available();

        return SequenceStatus.Disabled();
    }

    // ── Data model ────────────────────────────────────────────────────

    private class SequenceItem
    {
        public DialogueSequenceSO Sequence;
        public SequenceStatus Status = SequenceStatus.EditMode("Edit Mode");
        public bool ForceEnabled;
    }

    // ── Window state ──────────────────────────────────────────────────

    private DialogueSequenceSO _selectedSequence;
    private double _lastRefreshTime;
    private bool _uiBuilt;
    private bool _isUpdatingSelection;
    private SequenceItem _detailsItem;

    private MultiColumnListView _listView;
    private List<SequenceItem> _items = new();
    private VisualElement _conditionDetailsPanel;
    private ScrollView _conditionDetailsContent;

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
        if (!Application.isPlaying) return;
        if (EditorApplication.timeSinceStartup - _lastRefreshTime < 0.5) return;
        _lastRefreshTime = EditorApplication.timeSinceStartup;
        UpdateStatuses();
    }

    private void OnSelectionChanged()
    {
        if (_isUpdatingSelection) return;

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
        if (_listView == null) return;
        int index = _items.FindIndex(i => i.Sequence == seq);
        if (index < 0) return;
        _isUpdatingSelection = true;
        _listView.SetSelection(index);
        _isUpdatingSelection = false;
    }

    private void OnPlayModeStateChanged(PlayModeStateChange state) => UpdateStatuses();
    private void CreateGUI() => BuildUI();

    // ── Build UI ──────────────────────────────────────────────────────

    private void BuildUI()
    {
        _uiBuilt = true;
        _items.Clear();
        rootVisualElement.Clear();

        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ShapeTheState/GameplayEditor/DialogueOutliner/DialogueOutliner.uss");
        Debug.Assert(styleSheet);
        rootVisualElement.styleSheets.Add(styleSheet);

        var container = new VisualElement { name = "container", style = { flexGrow = 1 } };
        rootVisualElement.Add(container);

        // List view
        _listView = new MultiColumnListView { reorderable = false };
        _listView.AddToClassList("sequences-table");

        _listView.columns.Add(new Column { name = "Sequence", title = "Sequence", width = 200, makeCell = MakeNameCell, bindCell = BindNameCell });
        _listView.columns.Add(new Column { name = "Status",   title = "Status",   width = 0, stretchable = true, makeCell = MakeStatusCell, bindCell = BindStatusCell });
        _listView.columns.Add(new Column { name = "Force",    title = "Force",    width = 50, makeCell = MakeForceCell, bindCell = BindForceCell });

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

        // Condition details panel (collapsed by default)
        _conditionDetailsPanel = new VisualElement { name = "condition-details" };
        _conditionDetailsPanel.AddToClassList("condition-details-panel");
        _conditionDetailsPanel.style.display = DisplayStyle.None;

        var detailsHeader = new Label("Condition Details");
        detailsHeader.AddToClassList("condition-details-header");
        _conditionDetailsPanel.Add(detailsHeader);

        _conditionDetailsContent = new ScrollView { name = "condition-details-content" };
        _conditionDetailsContent.AddToClassList("condition-details-content");
        _conditionDetailsPanel.Add(_conditionDetailsContent);
        container.Add(_conditionDetailsPanel);

        // Footer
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
        if (_isUpdatingSelection) return;
        var item = selectedItems.FirstOrDefault() as SequenceItem;
        if (item == null) return;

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

    // ── Status update ─────────────────────────────────────────────────

    public void UpdateStatuses()
    {
        if (!_uiBuilt) { BuildUI(); return; }

        WorldConditionsService conditionsService = null;
        DialogueHistoryService historyService = null;
        SequencePoolService poolService = null;
        SequenceScheduler scheduler = null;
        DialogueService dialogueService = null;
        DayNightCycleController calendar = null;

        if (Application.isPlaying)
        {
            var sceneContext = FindFirstObjectByType<SceneContext>();
            if (sceneContext != null)
            {
                conditionsService = sceneContext.Container.TryResolve<WorldConditionsService>();
                historyService     = sceneContext.Container.TryResolve<DialogueHistoryService>();
                poolService        = sceneContext.Container.TryResolve<SequencePoolService>();
                scheduler          = sceneContext.Container.TryResolve<SequenceScheduler>();
                dialogueService    = sceneContext.Container.TryResolve<DialogueService>();
                calendar           = sceneContext.Container.TryResolve<DayNightCycleController>();
            }
        }

        foreach (var item in _items)
        {
            item.Status = ComputeStatus(item.Sequence, conditionsService, historyService, poolService, scheduler, dialogueService, calendar);
        }

        _listView.RefreshItems();

        // Refresh the details panel if it's open
        if (_detailsItem != null && _conditionDetailsPanel.style.display != DisplayStyle.None)
            ShowConditionDetails(_detailsItem);
    }

    // ── Condition details panel ───────────────────────────────────────

    private void ShowConditionDetails(SequenceItem item)
    {
        _detailsItem = item;
        _conditionDetailsContent.Clear();

        var seq = item.Sequence;
        if (seq.Conditions?.Conditions == null || seq.Conditions.Conditions.Count == 0)
        {
            var empty = new Label("No conditions defined on this sequence.");
            empty.AddToClassList("condition-row-label");
            _conditionDetailsContent.Add(empty);
            _conditionDetailsPanel.style.display = DisplayStyle.Flex;
            return;
        }

        WorldConditionsService conditionsService = null;
        if (Application.isPlaying)
        {
            var sceneContext = FindFirstObjectByType<SceneContext>();
            conditionsService = sceneContext?.Container.TryResolve<WorldConditionsService>();
        }

        foreach (var cond in seq.Conditions.Conditions)
        {
            bool? passed = conditionsService != null ? conditionsService.EvaluateCondition(cond) : null;
            var row = BuildConditionRow(cond, passed);
            _conditionDetailsContent.Add(row);
        }

        _conditionDetailsPanel.style.display = DisplayStyle.Flex;
    }

    private static VisualElement BuildConditionRow(IWorldConditionSpec condition, bool? passed)
    {
        var row = new VisualElement();
        row.AddToClassList("condition-row");

        var icon = new VisualElement();
        icon.AddToClassList("condition-icon");
        if (passed.HasValue)
        {
            icon.AddToClassList(passed.Value ? "condition-icon-pass" : "condition-icon-fail");
        }
        else
        {
            icon.AddToClassList("condition-icon-unknown");
        }
        row.Add(icon);

        var label = new Label(condition.GetType().Name);
        label.AddToClassList("condition-row-label");
        row.Add(label);

        if (passed.HasValue)
        {
            var result = new Label(passed.Value ? "Passed" : "Failed");
            result.AddToClassList("condition-result");
            result.AddToClassList(passed.Value ? "condition-result-pass" : "condition-result-fail");
            row.Add(result);
        }

        return row;
    }

    // ── Cell factories ────────────────────────────────────────────────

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

    private VisualElement MakeStatusCell()
    {
        var container = new VisualElement();
        container.AddToClassList("status-cell");
        container.AddToClassList("cell-contents");
        container.style.flexDirection = FlexDirection.Row;
        container.style.alignItems = Align.Center;
        container.style.overflow = Overflow.Hidden;

        var label = new Label { name = "status-label" };
        container.Add(label);

        var detailsBtn = new Button { name = "details-btn", text = "?" };
        detailsBtn.AddToClassList("details-button");
        detailsBtn.RegisterCallback<ClickEvent>(OnDetailsButtonClicked);
        container.Add(detailsBtn);

        return container;
    }

    private void BindStatusCell(VisualElement element, int index)
    {
        var item = _items[index];
        var status = item.Status;

        var label = element.Q<Label>("status-label");
        label.text = status.Text;
        label.style.color = new StyleColor(status.Color);

        var btn = element.Q<Button>("details-btn");
        btn.style.display = status.HasConditionDetails ? DisplayStyle.Flex : DisplayStyle.None;
        btn.userData = item;
    }

    private void OnDetailsButtonClicked(ClickEvent evt)
    {
        var btn = (Button)evt.currentTarget;
        var item = (SequenceItem)btn.userData;
        ShowConditionDetails(item);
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
