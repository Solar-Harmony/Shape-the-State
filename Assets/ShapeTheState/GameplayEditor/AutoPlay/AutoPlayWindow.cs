using System;
using System.Collections.Generic;
using ShapeTheState.Gameplay.Input;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.GameplayEditor.AutoPlay;

public class AutoPlayWindow : EditorWindow
{
    private const string EnabledPrefKey = "ShapeTheState.AutoPlay.Enabled";
    private const string ModePrefKey = "ShapeTheState.AutoPlay.Mode";
    private const string DelayPrefKey = "ShapeTheState.AutoPlay.Delay";

    private enum ChoiceMode
    {
        FirstOnly,
        RandomOnly,
    }

    private static readonly string[] ModeLabels = { "First option only", "Random option only" };

    private static bool _isAutoPlaying;
    private static ChoiceMode _mode;
    private static float _delaySeconds;

    private Button _button;
    private PopupField<string> _modeDropdown;
    private Slider _delaySlider;
    private Label _delayLabel;
    private VisualElement _controlsArea;

    [MenuItem("Tools/Shape the State/Auto Play")]
    private static void OpenWindow()
    {
        var wnd = GetWindow<AutoPlayWindow>();
        wnd.titleContent = new GUIContent("Auto Play");
        wnd.minSize = new Vector2(220, 140);
    }

    private void OnEnable()
    {
        _isAutoPlaying = SessionState.GetBool(EnabledPrefKey, false);
        _mode = (ChoiceMode)SessionState.GetInt(ModePrefKey, 0);
        _delaySeconds = SessionState.GetFloat(DelayPrefKey, 0.2f);
        EditorApplication.update += OnEditorUpdate;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        _isAutoPlaying = false;
    }

    private void CreateGUI()
    {
        rootVisualElement.style.paddingLeft = 6;
        rootVisualElement.style.paddingRight = 6;
        rootVisualElement.style.paddingTop = 6;
        rootVisualElement.style.paddingBottom = 6;

        // ── Button ─────────────────────────────────────────────────────
        _button = new Button(ToggleAutoPlay) { name = "auto-play-button" };
        _button.style.height = 32;
        _button.style.fontSize = 14;
        _button.style.unityFontStyleAndWeight = FontStyle.Bold;
        rootVisualElement.Add(_button);

        // ── Controls ───────────────────────────────────────────────────
        _controlsArea = new VisualElement { name = "controls-area" };
        _controlsArea.style.paddingTop = 6;

        // Mode dropdown
        _modeDropdown = new PopupField<string>(new List<string>(ModeLabels), (int)_mode) { label = "Mode" };
        _modeDropdown.RegisterValueChangedCallback(_ =>
        {
            _mode = (ChoiceMode)_modeDropdown.index;
            SessionState.SetInt(ModePrefKey, _modeDropdown.index);
        });
        _controlsArea.Add(_modeDropdown);

        // Delay slider
        var delayRow = new VisualElement();
        delayRow.style.flexDirection = FlexDirection.Row;
        delayRow.style.alignItems = Align.Center;
        delayRow.style.paddingTop = 6;

        var delayHeader = new Label("Delay");
        delayHeader.style.minWidth = 38;
        delayRow.Add(delayHeader);

        _delaySlider = new Slider(0f, 2f) { value = _delaySeconds, name = "delay-slider" };
        _delaySlider.style.flexGrow = 1;
        _delaySlider.RegisterValueChangedCallback(evt =>
        {
            _delaySeconds = evt.newValue;
            SessionState.SetFloat(DelayPrefKey, evt.newValue);
            _delayLabel.text = FormatDelay(evt.newValue);
        });
        delayRow.Add(_delaySlider);

        _delayLabel = new Label(FormatDelay(_delaySeconds));
        _delayLabel.style.minWidth = 48;
        _delayLabel.style.unityTextAlign = TextAnchor.MiddleRight;
        delayRow.Add(_delayLabel);

        _controlsArea.Add(delayRow);
        rootVisualElement.Add(_controlsArea);

        RefreshUI();
    }

    private static string FormatDelay(float seconds)
    {
        return seconds < 0.01f ? "0ms" : $"{seconds * 1000:F0}ms";
    }

    private double _lastActionTime;

    private void ToggleAutoPlay()
    {
        if (!Application.isPlaying)
            return;

        _isAutoPlaying = !_isAutoPlaying;
        _lastActionTime = 0d;
        SessionState.SetBool(EnabledPrefKey, _isAutoPlaying);
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (_button == null)
            return;

        if (!Application.isPlaying)
        {
            _button.text = "Start Auto Play";
            _button.SetEnabled(false);
            _modeDropdown?.SetEnabled(false);
            _delaySlider?.SetEnabled(true);
            return;
        }

        _button.text = _isAutoPlaying ? "■ Stop Auto Play" : "▶ Start Auto Play";
        _button.SetEnabled(true);
        _modeDropdown?.SetEnabled(!_isAutoPlaying);
        _delaySlider?.SetEnabled(true);
    }

    private void OnEditorUpdate()
    {
        if (!_isAutoPlaying || !Application.isPlaying)
            return;

        // Throttle
        double now = EditorApplication.timeSinceStartup;
        if (now - _lastActionTime < _delaySeconds)
            return;
        _lastActionTime = now;

        var controller = ResolveDialogueInputController();
        if (controller == null)
            return;

        controller.ForceConfirm();
        controller.ForceChoice(PickChoiceIndex());
    }

    private int PickChoiceIndex()
    {
        return _mode switch
        {
            ChoiceMode.FirstOnly => 0,
            ChoiceMode.RandomOnly => UnityEngine.Random.Range(0, 3),
            _ => 0,
        };
    }

    private void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            _isAutoPlaying = false;
            _lastActionTime = 0d;
            SessionState.SetBool(EnabledPrefKey, false);
        }

        if (state is PlayModeStateChange.EnteredPlayMode or PlayModeStateChange.ExitingPlayMode)
            RefreshUI();
    }

    private static PlayerChoiceInputController ResolveDialogueInputController()
    {
        if (!Application.isPlaying)
            return null;

        var sceneContext = FindFirstObjectByType<SceneContext>();
        return sceneContext?.Container.TryResolve<PlayerChoiceInputController>();
    }
}
