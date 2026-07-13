using System.Collections.Generic;
using System.Reflection;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.Editor;

public static class TimeOfDayEditorToolbar
{
    private const string ElementPath = "Shape the State/Time of Day";
    private const string StyleSheetPath = "Assets/ShapeTheState/UI/Editor/TimeOfDayEditorToolbar.uss";
    private const string ToolbarClassName = "time-of-day-toolbar";

    private static TimeOfDayService _service;
    private static StyleSheet _styleSheet;

    [MainToolbarElement(ElementPath, defaultDockPosition = MainToolbarDockPosition.Left)]
    private static IEnumerable<MainToolbarElement> CreateTimeOfDayControls()
    {
        Refresh();
        var playing = Application.isPlaying && _service != null;
        var current = playing ? _service.CurrentPhase : TimeOfDayPhase.Day;

        var phaseDay = TimeOfDayPhase.Day;
        var phaseSunset = TimeOfDayPhase.Sunset;
        var phaseTwilight = TimeOfDayPhase.Twilight;
        var phaseNight = TimeOfDayPhase.Night;

        yield return new MainToolbarToggle(
            new MainToolbarContent("Day", "Set time of day to Day"),
            current == TimeOfDayPhase.Day,
            v => OnToggleClicked(v, phaseDay)
        ) { enabled = playing };
        yield return new MainToolbarToggle(
            new MainToolbarContent("Sunset", "Set time of day to Sunset"),
            current == TimeOfDayPhase.Sunset,
            v => OnToggleClicked(v, phaseSunset)
        ) { enabled = playing };
        yield return new MainToolbarToggle(
            new MainToolbarContent("Twilight", "Set time of day to Twilight"),
            current == TimeOfDayPhase.Twilight,
            v => OnToggleClicked(v, phaseTwilight)
        ) { enabled = playing };
        yield return new MainToolbarToggle(
            new MainToolbarContent("Night", "Set time of day to Night"),
            current == TimeOfDayPhase.Night,
            v => OnToggleClicked(v, phaseNight)
        ) { enabled = playing };
        yield return new MainToolbarButton(
            new MainToolbarContent("Cycle", LoadCycleIcon(), "Cycle through phases to Day"),
            OnCycleClicked
        ) { enabled = playing };
    }

    private static void OnToggleClicked(bool turnedOn, TimeOfDayPhase phase)
    {
        if (_service == null)
            return;
        if (turnedOn)
            _service.SetPhase(phase);
        RefreshToolbar();
    }

    private static void OnCycleClicked()
    {
        if (_service == null)
            return;
        _service.CycleToDay().Forget();
        RefreshToolbar();
    }

    static TimeOfDayEditorToolbar()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.update += OnEditorUpdate;
    }

    private static float _lastRefreshTime;

    private static void OnEditorUpdate()
    {
        if (Time.realtimeSinceStartup - _lastRefreshTime < 1f)
            return;
        _lastRefreshTime = Time.realtimeSinceStartup;

        if (Application.isPlaying && _service == null)
        {
            Refresh();
            if (_service != null)
                RefreshToolbar();
        }
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        Refresh();
        RefreshToolbar();
    }

    private static void RefreshToolbar()
    {
        EditorApplication.delayCall += () =>
        {
            MainToolbar.Refresh(ElementPath);
            EditorApplication.delayCall += ApplyStyling;
        };
    }

    private static void ApplyStyling()
    {
        var root = ResolveOverlayRoot();
        if (root == null)
            return;

        var styleSheet = LoadStyleSheet();
        if (styleSheet != null && !root.styleSheets.Contains(styleSheet))
            root.styleSheets.Add(styleSheet);

        var strip = root.Q<VisualElement>(className: "unity-toolbar-overlay");
        if (strip != null && !strip.ClassListContains(ToolbarClassName))
            strip.AddToClassList(ToolbarClassName);
    }

    private static VisualElement ResolveOverlayRoot()
    {
        var tryGetOverlay = typeof(MainToolbar).GetMethod(
            "TryGetOverlay",
            BindingFlags.NonPublic | BindingFlags.Static);
        if (tryGetOverlay == null)
            return null;

        var args = new object[] { ElementPath, null };
        if (tryGetOverlay.Invoke(null, args) is not true)
            return null;

        return args[1] is Overlay overlay ? overlay.rootVisualElement : null;
    }

    private static StyleSheet LoadStyleSheet()
    {
        if (_styleSheet == null)
            _styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);
        return _styleSheet;
    }

    private static Texture2D LoadCycleIcon()
    {
        return EditorGUIUtility.IconContent("Refresh").image as Texture2D;
    }

    private static void Refresh()
    {
        _service = null;
        if (Application.isPlaying)
        {
            var sceneContext = Object.FindFirstObjectByType<SceneContext>();
            if (sceneContext != null)
                _service = sceneContext.Container.TryResolve<TimeOfDayService>();
        }
    }
}
