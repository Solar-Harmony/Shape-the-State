using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Gameplay.World.Attributes;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using Zenject;

namespace ShapeTheState.GameplayEditor.DialogueOutliner;

public class DialogueOutlinerWindow : EditorWindow
{
    // ── Status system ────────────────────────────────────────────────

    public enum OutlinerStatus
    {
        NotApplicable,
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

        private static readonly Color Green = new(0.25f, 0.80f, 0.25f);
        private static readonly Color Cyan  = new(0.25f, 0.80f, 0.85f);
        private static readonly Color Amber = new(0.85f, 0.75f, 0.20f);
        private static readonly Color Red   = new(0.85f, 0.20f, 0.20f);
        private static readonly Color Gray  = new(0.50f, 0.50f, 0.50f);

        public static SequenceStatus Invalid()    => new(OutlinerStatus.NotApplicable, "Invalid", Red);
        public static SequenceStatus NotApplicable()    => new(OutlinerStatus.NotApplicable, "N/A", Gray);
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
            return SequenceStatus.NotApplicable();

        int today = calendar.CurrentDay;
        int scheduledDay = scheduler.GetScheduledDay(seq);
        int reEnableDay = scheduler.GetReEnableDay(seq);
        bool inPool = pool.IsAvailable(seq);
        bool anyConditions = seq.Conditions?.Conditions is { Count: > 0 };
        bool condPass = !anyConditions || conditions.Evaluate(seq.Conditions);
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
        public SequenceStatus Status = SequenceStatus.NotApplicable();
        public bool ForceEnabled;
    }

    // ── Window state ──────────────────────────────────────────────────

    private DialogueSequenceSO _selectedSequence;
    private double _lastRefreshTime;
    private bool _uiBuilt;
    private bool _isUpdatingSelection;
    private SequenceItem _detailsItem;

    private MultiColumnListView _listView;
    private List<SequenceItem> _allItems = new();     // master list (never filtered out)
    private List<SequenceItem> _items = new();        // displayed list (filtered)
    private ToolbarSearchField _searchField;

    private Label _dayLabel;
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
        _allItems.Clear();
        _items.Clear();
        rootVisualElement.Clear();

        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ShapeTheState/GameplayEditor/DialogueOutliner/DialogueOutliner.uss");
        Debug.Assert(styleSheet);
        rootVisualElement.styleSheets.Add(styleSheet);

        var container = new VisualElement { name = "container", style = { flexGrow = 1 } };
        rootVisualElement.Add(container);

        // Search bar
        var searchBar = new VisualElement();
        searchBar.AddToClassList("search-bar");
        _searchField = new ToolbarSearchField();
        _searchField.placeholderText = "Filter sequences...";
        _searchField.style.width = new StyleLength(StyleKeyword.Auto);
        _searchField.style.flexGrow = 1;
        _searchField.RegisterValueChangedCallback(evt => ApplyFilterAndSort());
        searchBar.Add(_searchField);

        _dayLabel = new Label { name = "day-label", text = Application.isPlaying ? "" : "Day ---" };
        _dayLabel.AddToClassList("day-label");
        searchBar.Add(_dayLabel);
        container.Add(searchBar);

        _listView = new MultiColumnListView { reorderable = false, sortingMode = ColumnSortingMode.Default };
        _listView.AddToClassList("sequences-table");

        _listView.columns.Add(new Column
        {
            name = "Sequence", title = "Sequence", width = 200,
            makeCell = MakeNameCell, bindCell = BindNameCell,
            comparison = (i1, i2) => string.CompareOrdinal(_items[i1].Sequence.name, _items[i2].Sequence.name)
        });
        _listView.columns.Add(new Column
        {
            name = "Status", title = "Status", width = 0, stretchable = true, sortable = false,
            makeCell = MakeStatusCell, bindCell = BindStatusCell
        });
        _listView.columns.Add(new Column
        {
            name = "Force", title = "Force", width = 50,
            makeCell = MakeForceCell, bindCell = BindForceCell,
            comparison = (i1, i2) => _items[i1].ForceEnabled.CompareTo(_items[i2].ForceEnabled)
        });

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
            _allItems.Add(new SequenceItem
            {
                Sequence = seq,
#if UNITY_EDITOR
                ForceEnabled = SequencePoolService.DebugOverrideSequences.Contains(seq)
#endif
            });
        }

        ApplyFilterAndSort();
        container.Add(_listView);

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

    // ── Search ────────────────────────────────────────────────────────

    private void ApplyFilterAndSort()
    {
        string search = _searchField?.value?.Trim() ?? "";

        IEnumerable<SequenceItem> query = _allItems;

        if (search.Length > 0)
        {
            string lower = search.ToLowerInvariant();
            query = query.Where(i => i.Sequence.name.ToLowerInvariant().Contains(lower));
        }

        _items.Clear();
        _items.AddRange(query);
        _listView.itemsSource = _items;
        _listView.RefreshItems();
    }

    // ── Selection ─────────────────────────────────────────────────────

    private void OnListViewSelectionChanged(IEnumerable<object> selectedItems)
    {
        HideConditionDetails();

        if (_isUpdatingSelection) return;
        var item = selectedItems.FirstOrDefault() as SequenceItem;
        if (item == null) return;

        _isUpdatingSelection = true;
        _selectedSequence = item.Sequence;
        Selection.activeObject = item.Sequence;
        EditorGUIUtility.PingObject(item.Sequence);
        _isUpdatingSelection = false;

        ShowConditionDetails(item);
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

        WorldAttributesService attributesService = null;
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
                attributesService = sceneContext.Container.TryResolve<WorldAttributesService>();
                conditionsService = sceneContext.Container.TryResolve<WorldConditionsService>();
                historyService     = sceneContext.Container.TryResolve<DialogueHistoryService>();
                poolService        = sceneContext.Container.TryResolve<SequencePoolService>();
                scheduler          = sceneContext.Container.TryResolve<SequenceScheduler>();
                dialogueService    = sceneContext.Container.TryResolve<DialogueService>();
                calendar           = sceneContext.Container.TryResolve<DayNightCycleController>();
            }
        }

        foreach (var item in _allItems)
        {
            if (attributesService?.AttributesLoaded.Task.Status != UniTaskStatus.Succeeded)
                item.Status = SequenceStatus.NotApplicable();
            else
                item.Status = ComputeStatus(item.Sequence, conditionsService, historyService, poolService, scheduler, dialogueService, calendar);
        }

        _dayLabel.text = calendar != null ? $"Day {calendar.CurrentDay}" : "Day ---";

        _listView.RefreshItems();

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
            HideConditionDetails();
            return;
        }

        WorldConditionsService conditionsService = null;
        if (Application.isPlaying)
        {
            var sceneContext = FindFirstObjectByType<SceneContext>();
            conditionsService = sceneContext?.Container.TryResolve<WorldConditionsService>();
        }

        foreach (var condSpec in seq.Conditions.Conditions)
        {
            _conditionDetailsContent.Add(BuildConditionRow(condSpec, conditionsService));
        }

        _conditionDetailsPanel.style.display = DisplayStyle.Flex;
    }

    private static VisualElement BuildConditionRow(IWorldConditionSpec condition, WorldConditionsService evaluator)
    {
        var row = new VisualElement();
        row.AddToClassList("condition-row");

        string labelText;
        bool? met = null;
        bool invalid = false;

        try
        {
            labelText = condition.Describe();
        }
        catch
        {
            labelText = "<INVALID CONDITION>";
            invalid = true;
        }

        if (!invalid && evaluator != null)
        {
            try
            {
                met = evaluator.EvaluateCondition(condition);
            }
            catch
            {
                invalid = true;
                labelText = "<INVALID CONDITION>";
            }
        }

        var icon = new VisualElement();
        icon.AddToClassList("condition-icon");
        if (invalid)
            icon.AddToClassList("condition-icon-invalid");
        else if (met.HasValue)
            icon.AddToClassList(met.Value ? "condition-icon-pass" : "condition-icon-fail");
        else
            icon.AddToClassList("condition-icon-unknown");
        row.Add(icon);

        var label = new Label(labelText);
        label.AddToClassList("condition-row-label");
        row.Add(label);

        if (met.HasValue)
        {
            var result = new Label(met.Value ? "Met" : "Unmet");
            result.AddToClassList("condition-result");
            result.AddToClassList(met.Value ? "condition-result-pass" : "condition-result-fail");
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

        if (_detailsItem == item)
            HideConditionDetails();
        else
            ShowConditionDetails(item);
    }

    private void HideConditionDetails()
    {
        _detailsItem = null;
        _conditionDetailsPanel.style.display = DisplayStyle.None;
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
