using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Events;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using ShapeTheState.Editor.DialogueSystem;

namespace ShapeTheState.Editor
{
    public class DialogueGraphWindow : EditorWindow
    {
        private DialogueGraphView _graphView;
        [SerializeField] private Vector3 _graphViewPosition = Vector3.zero;
        [SerializeField] private Vector3 _graphViewScale = Vector3.one;
        private DialogueSequenceSO _selectedSequence;
        
        private bool _refreshRequested;
        private double _lastRefreshTime;
        private double _ignoreRefreshesUntilTime;
        private const double RefreshCooldown = 0.5;

        public static DialogueGraphWindow Instance { get; private set; }

        public void IgnoreRefreshes(float duration)
        {
            _ignoreRefreshesUntilTime = EditorApplication.timeSinceStartup + duration;
        }

        [MenuItem("Window/Shape the State/Dialogue Graph")]
        public static void ShowWindow()
        {
            var wnd = GetWindow<DialogueGraphWindow>();
            wnd.titleContent = new GUIContent("Dialogue Graph", EditorGUIUtility.IconContent("d_UnityEditor.Graphs.AnimatorControllerTool").image);
        }

        private void CreateGUI()
        {
            RefreshWindow();
        }

        private void OnEnable()
        {
            Instance = this;
            titleContent = new GUIContent("Dialogue Graph", EditorGUIUtility.IconContent("d_UnityEditor.Graphs.AnimatorControllerTool").image);
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            Undo.undoRedoPerformed += RequestRefresh;
            EditorApplication.projectChanged += RequestRefresh;
            Undo.postprocessModifications += OnPostprocessModifications;
            EditorApplication.update += OnUpdate;
            Selection.selectionChanged += OnSelectionChanged;
            
            OnSelectionChanged();
        }

        private void OnDisable()
        {
            if (_graphView != null)
            {
#pragma warning disable CS0618
                _graphViewPosition = _graphView.viewTransform.position;
                _graphViewScale = _graphView.viewTransform.scale;
#pragma warning restore CS0618
            }
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            Undo.undoRedoPerformed -= RequestRefresh;
            EditorApplication.projectChanged -= RequestRefresh;
            Undo.postprocessModifications -= OnPostprocessModifications;
            EditorApplication.update -= OnUpdate;
            Selection.selectionChanged -= OnSelectionChanged;
        }

        private void OnSelectionChanged()
        {
            if (Selection.activeObject is DialogueSequenceSO seq)
            {
                if (_selectedSequence != seq)
                {
                    _selectedSequence = seq;
                    RequestRefresh();
                }
            }
            else if (_selectedSequence != null && Selection.activeObject == null) // keep showing unless explicitly clearing or selecting something else
            {
                // we keep the selection, or if we select something else that is not a dialogue sequence, we still keep it.
                // Wait, maybe we want to clear if selection is null?
                // Let's keep it if we select other things, unless they want it to clear.
                // Actually, let's just do nothing if they select a non-sequence object, so the graph stays open.
            }
        }

        private void OnUpdate()
        {
            if (_refreshRequested && EditorApplication.timeSinceStartup - _lastRefreshTime > RefreshCooldown)
            {
                _refreshRequested = false;
                _lastRefreshTime = EditorApplication.timeSinceStartup;
                RefreshWindow();
            }
        }

        private void RequestRefresh()
        {
            if (EditorApplication.timeSinceStartup < _ignoreRefreshesUntilTime) return;
            _refreshRequested = true;
        }

        private UndoPropertyModification[] OnPostprocessModifications(UndoPropertyModification[] modifications)
        {
            foreach (var mod in modifications)
            {
                if (mod.currentValue.target is DialogueSequenceSO && mod.currentValue.target == _selectedSequence)
                {
                    RequestRefresh();
                    break;
                }
            }
            return modifications;
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            RequestRefresh();
        }

        private void RefreshWindow()
        {
            var container = rootVisualElement.Q<VisualElement>("main-container");
            if (container == null)
            {
                rootVisualElement.Clear();
                
                var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ShapeTheState/GameplayEditor/DialogueSystem/DialogueGraph.uss");
                if (styleSheet != null) rootVisualElement.styleSheets.Add(styleSheet);
                
                container = new VisualElement { name = "main-container", style = { flexGrow = 1 } };
                rootVisualElement.Add(container);

                _graphView = new DialogueGraphView(this);
                _graphView.UpdateViewTransform(_graphViewPosition, _graphViewScale);
                _graphView.OnRequestRefresh = RequestRefresh;
                container.Add(_graphView);

                var floatingBar = new VisualElement();
                floatingBar.AddToClassList("floating-button-bar");
                floatingBar.pickingMode = PickingMode.Ignore;
                container.Add(floatingBar);

                var newBtn = new Button(() => {
                    CreateNewSequenceAsset();
                }) { tooltip = "New Sequence" };
                newBtn.pickingMode = PickingMode.Position;
                newBtn.AddToClassList("floating-button");
                var newBtnIcon = new VisualElement() { name = "icon" };
                newBtnIcon.style.backgroundImage = (Texture2D)EditorGUIUtility.IconContent("d_CreateAddNew").image;
                newBtn.Add(newBtnIcon);
                floatingBar.Add(newBtn);

                var refreshBtn = new Button(RefreshWindow) { tooltip = "Refresh Graph" };
                refreshBtn.pickingMode = PickingMode.Position;
                refreshBtn.AddToClassList("floating-button");
                var refreshBtnIcon = new VisualElement() { name = "icon" };
                refreshBtnIcon.style.backgroundImage = (Texture2D)EditorGUIUtility.IconContent("d_Refresh").image;
                refreshBtn.Add(refreshBtnIcon);
                floatingBar.Add(refreshBtn);
            }

            if (_graphView != null)
            {
#pragma warning disable CS0618
                _graphViewPosition = _graphView.viewTransform.position;
                _graphViewScale = _graphView.viewTransform.scale;
#pragma warning restore CS0618
            }

            if (_selectedSequence != null)
            {
                _graphView.Populate(_selectedSequence);
            }
            else
            {
                _graphView.Populate(null);
            }
        }

        private void CreateNewSequenceAsset()
        {
            var seq = ScriptableObject.CreateInstance<DialogueSequenceSO>();
            string folder = "Assets/_ShapeTheStateAssets/Dialogue/Sequences";
            if (!AssetDatabase.IsValidFolder(folder)) {
                folder = "Assets";
            }
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/New Sequence.asset");
            AssetDatabase.CreateAsset(seq, path);
            AssetDatabase.SaveAssets();
            
            Selection.activeObject = seq;
            
            rootVisualElement.schedule.Execute(() => {
                _graphView.AutoFormat();
            }).StartingIn(600);
        }
    }
}