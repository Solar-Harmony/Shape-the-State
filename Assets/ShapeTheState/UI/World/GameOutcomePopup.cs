using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.Kingdom;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.Kingdom
{
    public class GameOutcomePopup : MonoBehaviour
    {
        [SerializeField]
        private UIDocument _ui;

        [Inject] private GameOutcomeManager _gameOutcomeManager;
        [Inject] private DayNightCycleController _dayCycleController;

        private VisualElement _root;
        private Label _outcome;
        private Label _reason;
        private Label _daySurvived;
        private VisualElement _panel;

        private void Start()
        {
            _root = _ui.rootVisualElement;
            _panel = _root.Q<VisualElement>("panel");
            _outcome = _root.Q<Label>("outcome");
            _reason = _root.Q<Label>("reason");
            _daySurvived = _root.Q<Label>("daysSurvived");
            
            _panel.AddToClassList("hidden");

            _gameOutcomeManager.OnGameOver += HandleGameOver;
        }

        private void OnDestroy()
        {
            if (_gameOutcomeManager != null)
            {
                _gameOutcomeManager.OnGameOver -= HandleGameOver;
            }
        }

        private void HandleGameOver(GameOutcome outcome, string reason)
        {
            _outcome.text = outcome == GameOutcome.Victory ? "Victory!" : "Defeat!";
            _reason.text = reason;
            _daySurvived.text = $"You survived {_dayCycleController.CurrentDay} days";
            _panel.RemoveFromClassList("hidden");
        }
    }
}
