using System.Collections.Generic;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.UI.Visuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.GameplayEditor;

public class TimeOfDayEditorWindow : EditorWindow
{
    private const float RefreshInterval = 1f;

    private TimeOfDayService _timeOfDayService;
    private readonly List<TimeOfDayEffector> _effectors = new();

    private Button _dayButton;
    private Button _sunsetButton;
    private Button _twilightButton;
    private Button _nightButton;
    private VisualElement _effectorList;
    private Label _statusLabel;

    private float _lastRefreshTime;

    [MenuItem("Shape the State/Time of Day")]
    public static void ShowWindow()
    {
        var wnd = GetWindow<TimeOfDayEditorWindow>();
        wnd.titleContent = new GUIContent("Time of Day");
    }

    private void OnEnable()
    {
        EditorApplication.update += OnEditorUpdate;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        Refresh();
    }

    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    private void CreateGUI()
    {
        var root = rootVisualElement;
        root.style.paddingTop = 8;
        root.style.paddingBottom = 8;
        root.style.paddingLeft = 8;
        root.style.paddingRight = 8;

        _statusLabel = new Label("Enter Play Mode to control time of day.");
        _statusLabel.style.unityFontStyleAndWeight = FontStyle.Italic;
        _statusLabel.style.color = new Color(0.5f, 0.5f, 0.5f);
        _statusLabel.style.marginBottom = 8;
        root.Add(_statusLabel);

        var toggleBar = new VisualElement();
        toggleBar.style.flexDirection = FlexDirection.Row;
        toggleBar.style.marginBottom = 12;

        _dayButton = CreatePhaseButton("Day", TimeOfDayPhase.Day);
        _sunsetButton = CreatePhaseButton("Sunset", TimeOfDayPhase.Sunset);
        _twilightButton = CreatePhaseButton("Twilight", TimeOfDayPhase.Twilight);
        _nightButton = CreatePhaseButton("Night", TimeOfDayPhase.Night);

        toggleBar.Add(_dayButton);
        toggleBar.Add(_sunsetButton);
        toggleBar.Add(_twilightButton);
        toggleBar.Add(_nightButton);
        root.Add(toggleBar);

        var header = new Label("Effectors in Scene");
        header.style.unityFontStyleAndWeight = FontStyle.Bold;
        header.style.marginBottom = 6;
        root.Add(header);

        _effectorList = new VisualElement();
        root.Add(_effectorList);

        UpdateToggleState();
        BuildEffectorList();
    }

    private Button CreatePhaseButton(string label, TimeOfDayPhase phase)
    {
        var btn = new Button(() => OnPhaseClicked(phase));
        btn.text = label;
        btn.style.flexGrow = 1;
        btn.style.height = 24;
        btn.style.fontSize = 12;
        btn.style.unityTextAlign = TextAnchor.MiddleCenter;
        return btn;
    }

    private void OnPhaseClicked(TimeOfDayPhase phase)
    {
        if (!Application.isPlaying || _timeOfDayService == null)
            return;

        _timeOfDayService.SetPhase(phase);
        UpdateToggleState();
    }

    private void UpdateToggleState()
    {
        if (_dayButton == null)
            return;

        var playing = Application.isPlaying && _timeOfDayService != null;

        _dayButton.SetEnabled(playing);
        _sunsetButton.SetEnabled(playing);
        _twilightButton.SetEnabled(playing);
        _nightButton.SetEnabled(playing);

        if (_statusLabel != null)
            _statusLabel.text = playing ? string.Empty : "Enter Play Mode to control time of day.";

        if (!playing)
        {
            SetButtonHighlight(_dayButton, false);
            SetButtonHighlight(_sunsetButton, false);
            SetButtonHighlight(_twilightButton, false);
            SetButtonHighlight(_nightButton, false);
            return;
        }

        var current = _timeOfDayService.CurrentPhase;
        SetButtonHighlight(_dayButton, current == TimeOfDayPhase.Day);
        SetButtonHighlight(_sunsetButton, current == TimeOfDayPhase.Sunset);
        SetButtonHighlight(_twilightButton, current == TimeOfDayPhase.Twilight);
        SetButtonHighlight(_nightButton, current == TimeOfDayPhase.Night);
    }

    private static void SetButtonHighlight(Button btn, bool active)
    {
        btn.style.backgroundColor = active
            ? new StyleColor(new Color(0.28f, 0.45f, 0.72f))
            : new StyleColor(new Color(0.22f, 0.22f, 0.22f));
        btn.style.color = active
            ? Color.white
            : new Color(0.7f, 0.7f, 0.7f);
    }

    private void BuildEffectorList()
    {
        _effectorList.Clear();

        if (_effectors.Count == 0)
        {
            var emptyLabel = new Label("No effectors found in scene.");
            emptyLabel.style.color = new Color(0.5f, 0.5f, 0.5f);
            emptyLabel.style.unityFontStyleAndWeight = FontStyle.Italic;
            _effectorList.Add(emptyLabel);
            return;
        }

        foreach (var effector in _effectors)
        {
            if (effector == null)
                continue;

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 3;

            var dot = new Label("●");
            dot.style.marginRight = 6;
            dot.style.fontSize = 10;
            row.Add(dot);

            var label = new Label($"{effector.GetType().Name}  \u2014  {effector.gameObject.name}");
            label.style.fontSize = 11;
            row.Add(label);

            _effectorList.Add(row);
        }
    }

    private void OnEditorUpdate()
    {
        if (Time.realtimeSinceStartup - _lastRefreshTime < RefreshInterval)
            return;
        _lastRefreshTime = Time.realtimeSinceStartup;
        Refresh();
    }

    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        Refresh();
    }

    private void Refresh()
    {
        _timeOfDayService = null;
        if (Application.isPlaying)
        {
            var sceneContext = Object.FindFirstObjectByType<SceneContext>();
            if (sceneContext != null)
                _timeOfDayService = sceneContext.Container.TryResolve<TimeOfDayService>();
        }

        _effectors.Clear();
        _effectors.AddRange(Object.FindObjectsByType<TimeOfDayEffector>(FindObjectsSortMode.None));

        if (_effectorList != null)
            BuildEffectorList();
        UpdateToggleState();
    }
}
