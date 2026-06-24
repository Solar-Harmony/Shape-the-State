using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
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

        private CancellationToken _cancellationToken;

        [Inject] private SpeechBubbleVM _viewModel;

        public async UniTask ShowMessageAsync(string speakerName, string message, CancellationToken skipAnimationToken)
        {
            Init();

            bool wasActive = _isActive;
            _isActive = true;

            _speakerLabel.text = speakerName;
            _messageLabel.text = "";
            
            if (!wasActive)
            {
                _main.RemoveFromClassList("hidden");
                // Wait for animation
                await UniTask.Delay(250);
            }

            await TypewriteAsync(message, _messageLabel, skipAnimationToken);
        }

        public void Hide()
        {
            _main?.AddToClassList("hidden");
            _isActive = false;
        }

        private async UniTask TypewriteAsync(string message, Label messageLabel, CancellationToken skipAnimationToken)
        {
            for (int i = 0; i < message.Length; i++)
            {
                if (skipAnimationToken.IsCancellationRequested)
                    break;
                
                string visible = message[..(i + 1)];
                string hidden = message[(i + 1)..];
                messageLabel.text = $"{visible}<color=#00000000>{hidden}</color>";

                float charDelay = message[i] switch
                {
                    '.' or '!' or '?' => 0.16f,
                    ';' or ':' => 0.08f,
                    ',' => 0.04f,
                    _ => 0.02f
                };

                int delayMs = (int)(charDelay * _typewriteDelayMult * 1000);
                await UniTask.Delay(delayMs, cancellationToken: skipAnimationToken).SuppressCancellationThrow();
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