using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace BoleteHell.Utils.Advisor
{
    public class SpeechBubble : MonoBehaviour
    {
        [SerializeField]
        private UIDocument _ui;
        
        [SerializeField]
        private float _typewriteDelayMult = 1.0f;
        
        private VisualElement _root;
        private VisualElement _main;
        private Label _speakerLabel; 
        private Label _messageLabel; 
        private bool _isActive = false;
        private bool _isTyping = false;
        private bool _skipRequested = false;

        [Inject] private SpeechBubbleVM _viewModel;

        public async Task ShowMessageAsync(string speakerName, string message)
        {
            Init();

            bool wasActive = _isActive;
            _isActive = true;

            _speakerLabel.text = speakerName;
            _messageLabel.text = "";

            _skipRequested = false;

            if (!wasActive)
            {
                _main.RemoveFromClassList("hidden");
                // Wait for animation
                await Task.Delay(500);
            }

            _isTyping = true;
            await TypewriteAsync(message, _messageLabel);
            _isTyping = false;
        }

        public void SkipTypewriting()
        {
            _skipRequested = true;
        }

        public void Hide()
        {
            _main?.AddToClassList("hidden");
            _isActive = false;
            _isTyping = false;
        }

        private async Task TypewriteAsync(string message, Label messageLabel)
        {
            for (int i = 0; i < message.Length; i++)
            {
                if (_skipRequested) break;
                
                string visible = message.Substring(0, i + 1);
                string hidden = message.Substring(i + 1);
                messageLabel.text = $"{visible}<color=#00000000>{hidden}</color>";

                float charDelay = message[i] switch
                {
                    '.' or '!' or '?' => 0.16f,
                    ';' or ':' => 0.08f,
                    ',' => 0.04f,
                    _ => 0.02f
                };

                await Task.Delay((int)(charDelay * _typewriteDelayMult * 1000));
            }
            
            messageLabel.text = message;
        }

        private void Init()
        {
            Debug.Assert(_ui);
            
            if (_root != null)
                return;

            _root = _ui.rootVisualElement;
            _main = _root.Q<VisualElement>("main");
            Debug.Assert(_main != null);
            
            _speakerLabel = _root.Q<Label>("speaker");
            _messageLabel = _root.Q<Label>("message");

            _main.AddToClassList("hidden");
        }

        private void Start()
        {
            Init();
        }
    }
}