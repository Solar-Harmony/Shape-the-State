using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.GameplayLoop.Scheduler;
using ShapeTheState.Gameplay.World.Conditions;
using SolarHarmony.Config;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using Zenject;

namespace ShapeTheState.GameplayEditor.DialogueOutliner;

public class DialogueOutlinerWindow : EditorWindow
{
    // ── Runtime service resolution ─────────────────────────────────────

    private struct RuntimeServices
    {
        public WorldConditionsService Conditions;
        public DialogueHistory History;
        public DialogueSequencePool Sequenceses;
        public SequenceDayScheduler ScheduleScheduler;
        public SequenceRepeatCooldownScheduler SequenceRepeatCooldownScheduler;
        public DialoguePlayer Dialogue;
        public DayNightCycleController Calendar;
    }

    private static RuntimeServices ResolveRuntimeServices()
    {
        var result = new RuntimeServices();
        if (Application.isPlaying)
        {
            var sceneContext = FindFirstObjectByType<SceneContext>();
            if (sceneContext != null)
            {
                result.Conditions        = sceneContext.Container.TryResolve<WorldConditionsService>();
                result.History           = sceneContext.Container.TryResolve<DialogueHistory>();
                result.Sequenceses              = sceneContext.Container.TryResolve<DialogueSequencePool>();
                result.ScheduleScheduler = sceneContext.Container.TryResolve<SequenceDayScheduler>();
                result.SequenceRepeatCooldownScheduler = sceneContext.Container.TryResolve<SequenceRepeatCooldownScheduler>();
                result.Dialogue          = sceneContext.Container.TryResolve<DialoguePlayer>();
                result.Calendar          = sceneContext.Container.TryResolve<DayNightCycleController>();
            }
        }
        return result;
    }

    // ── Window state ──────────────────────────────────────────────────

    private DialogueSequenceSO _selectedSequence;
    private double _lastRefreshTime;
    private bool _uiBuilt;
    private bool _isUpdatingSelection;
    private SequenceItem _detailsItem;

    private MultiColumnListView _listView;
    private List<SequenceItem> _allItems = new();
    private List<SequenceItem> _items = new();
    private ToolbarSearchField _searchField;

    private int _renamingIndex = -1;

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
        if (EditorApplication.timeSinceStartup - _lastRefreshTime < 1.5) return;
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

        rootVisualElement.RegisterCallback<KeyDownEvent>(OnGlobalKeyDown);

        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ShapeTheState/GameplayEditor/DialogueOutliner/DialogueOutliner.uss");
        Debug.Assert(styleSheet);
        rootVisualElement.styleSheets.Add(styleSheet);

        var container = new VisualElement { name = "container", style = { flexGrow = 1 } };
        rootVisualElement.Add(container);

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
            name = "Speaker", title = "Speaker", width = 130,
            makeCell = MakeSpeakerCell, bindCell = BindSpeakerCell,
            comparison = (i1, i2) => string.CompareOrdinal(_items[i1].SpeakerName, _items[i2].SpeakerName)
        });
        _listView.columns.Add(new Column
        {
            name = "Status", title = "Status", width = 0, stretchable = true,
            makeCell = MakeStatusCell, bindCell = BindStatusCell,
            comparison = (i1, i2) => _items[i1].Status.Type.CompareTo(_items[i2].Status.Type)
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
                ForceEnabled = DialogueSequencePool.DebugOverrideSequences.Contains(seq)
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
            query = query.Where(i => i.Sequence.name.ToLowerInvariant().Contains(lower) || i.SpeakerName.ToLowerInvariant().Contains(lower));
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
        var config = LoadOutlinerConfig();
        string relativeFolder = config != null ? config.SequencesFolder : null;
        string folder = string.IsNullOrEmpty(relativeFolder) ? null : $"Assets/{relativeFolder}";

        if (string.IsNullOrEmpty(folder) || !AssetDatabase.IsValidFolder(folder))
        {
            Debug.LogError($"[DialogueOutliner] Cannot create a new sequence: configured folder '{relativeFolder}' is missing or outside the project. Set a valid folder (relative to Assets) in the DialogueOutlinerConfig (Solar Harmony > Game Config).");
            return;
        }

        var path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/NewSequence.asset");
        var seq = ScriptableObject.CreateInstance<DialogueSequenceSO>();
        AssetDatabase.CreateAsset(seq, path);
        AssetDatabase.SaveAssets();
        Selection.activeObject = seq;
        EditorGUIUtility.PingObject(seq);
        GetWindow<DialogueOutlinerWindow>().BuildUI();
    }

    private static DialogueOutlinerConfig LoadOutlinerConfig()
    {
        foreach (var master in ConfigRegistrySync.FindAllMasters())
        {
            foreach (var cfg in master.Configs)
            {
                if (cfg is DialogueOutlinerConfig outlinerConfig)
                    return outlinerConfig;
            }
        }
        return null;
    }

    // ── Status update ─────────────────────────────────────────────────

    public void UpdateStatuses()
    {
        if (!_uiBuilt) { BuildUI(); return; }

        var svc = ResolveRuntimeServices();

        foreach (var item in _allItems)
        {
            item.Status = StatusComputer.Compute(item.Sequence, svc.Conditions, svc.History, svc.Sequenceses, svc.ScheduleScheduler, svc.SequenceRepeatCooldownScheduler, svc.Dialogue, svc.Calendar);
        }

        _dayLabel?.text = svc.Calendar != null ? $"Day {svc.Calendar.CurrentDay}" : "Day ---";

        _listView?.RefreshItems();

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

        var conditionsService = ResolveRuntimeServices().Conditions;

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

    private VisualElement MakeNameCell()
    {
        var container = new VisualElement();
        container.style.flexDirection = FlexDirection.Row;
        container.style.flexGrow = 1;

        var label = new Label { name = "name-label" };
        label.AddToClassList("cell-contents");
        container.Add(label);

        var textField = new TextField { name = "rename-field", selectAllOnFocus = true };
        textField.AddToClassList("cell-contents");
        textField.style.display = DisplayStyle.None;
        container.Add(textField);

        container.AddManipulator(new ContextualMenuManipulator(evt =>
        {
            if (evt.currentTarget is VisualElement cell && cell.userData is int idx)
            {
                evt.menu.AppendAction("Rename", _ =>
                {
                    _listView.SetSelection(idx);
                    _renamingIndex = idx;
                    _listView.RefreshItems();
                });
            }
        }));

        return container;
    }

    private void BindNameCell(VisualElement element, int index)
    {
        element.userData = index;

        var label = element.Q<Label>("name-label");
        var textField = element.Q<TextField>("rename-field");

        if (index == _renamingIndex)
        {
            label.style.display = DisplayStyle.None;
            textField.style.display = DisplayStyle.Flex;
            textField.SetValueWithoutNotify(_items[index].Sequence.name);
            textField.schedule.Execute(() => textField.Focus());
            textField.RegisterCallback<KeyDownEvent>(OnRenameKeyDown, TrickleDown.TrickleDown);
            textField.RegisterCallback<FocusOutEvent>(OnRenameFocusOut);
        }
        else
        {
            label.style.display = DisplayStyle.Flex;
            label.text = _items[index].Sequence.name;
            textField.style.display = DisplayStyle.None;
            textField.UnregisterCallback<KeyDownEvent>(OnRenameKeyDown, TrickleDown.TrickleDown);
            textField.UnregisterCallback<FocusOutEvent>(OnRenameFocusOut);
        }
    }

    private static VisualElement MakeSpeakerCell()
    {
        var label = new Label();
        label.AddToClassList("cell-contents");
        return label;
    }

    private void BindSpeakerCell(VisualElement element, int index)
    {
        ((Label)element).text = _items[index].SpeakerName;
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

        if (evt.newValue)
            DialogueSequencePool.DebugOverrideSequences.Add(item.Sequence);
        else
            DialogueSequencePool.DebugOverrideSequences.Remove(item.Sequence);
    }

    private void OnGlobalKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode == KeyCode.F2 && _listView?.selectedIndex >= 0 && _renamingIndex < 0)
        {
            _renamingIndex = _listView.selectedIndex;
            _listView.RefreshItems();
            evt.StopPropagation();
        }
    }

    private void OnRenameKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
        {
            if (evt.currentTarget is TextField textField)
                CommitRename(textField.value);
            evt.StopPropagation();
        }
        else if (evt.keyCode == KeyCode.Escape)
        {
            CancelRename();
            evt.StopPropagation();
        }
    }

    private void OnRenameFocusOut(FocusOutEvent evt)
    {
        if (evt.currentTarget is TextField textField)
            CommitRename(textField.value);
    }

    private void CommitRename(string newName)
    {
        if (_renamingIndex < 0 || _renamingIndex >= _items.Count) return;

        var item = _items[_renamingIndex];
        string oldPath = AssetDatabase.GetAssetPath(item.Sequence);

        _renamingIndex = -1;
        _listView.RefreshItems();

        if (!string.IsNullOrWhiteSpace(newName) && newName.Trim() != item.Sequence.name)
        {
            string error = AssetDatabase.RenameAsset(oldPath, newName.Trim());
            if (!string.IsNullOrEmpty(error))
                Debug.LogError($"Failed to rename asset: {error}");
        }
    }

    private void CancelRename()
    {
        _renamingIndex = -1;
        _listView.RefreshItems();
    }
}
