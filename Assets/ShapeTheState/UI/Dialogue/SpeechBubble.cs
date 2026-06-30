using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue;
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
        private VisualElement _choices;
        private Label _speakerLabel; 
        private Label _messageLabel;
        private bool _isActive = false;

        private CancellationToken _cancellationToken;

        [Inject] private SpeechBubbleVM _viewModel;
        
        private void Start()
        {
            Init();
        }
        
        private void Init()
        {
            Debug.Assert(_ui);
            
            if (_root != null)
                return;

            _root = _ui.rootVisualElement;
            _main = _root.Q<VisualElement>("main");
            _choices = _root.Q<VisualElement>("choices");
            Debug.Assert(_main != null);
            Debug.Assert(_choices != null);
            
            _speakerLabel = _root.Q<Label>("speaker");
            _messageLabel = _root.Q<Label>("message");

            _main.AddToClassList("hidden");
        }

        public async UniTask ShowMessageAsync(MessageInfo info, CancellationToken skipAnimationToken)
        {
            Init();

            bool wasActive = _isActive;
            _isActive = true;

            _speakerLabel.text = info.SpeakerName;
            _messageLabel.text = "";

            const int maxChoices = 3;
            Debug.Assert(info.Choices.Length <= maxChoices, $"Only {maxChoices} choices supported by UI");
            for (int i = 0; i < maxChoices; i++)
            {
                VisualElement elem = _choices.Q(i.ToString());
                Label label = (Label)elem[0];

                if (i < info.Choices.Length)
                {
                    elem.style.display = new StyleEnum<DisplayStyle>(DisplayStyle.Flex);
                    label.text = info.Choices[i];
                }
                else
                {
                    elem.style.display = new StyleEnum<DisplayStyle>(DisplayStyle.None);
                }
            }
            
            if (!wasActive)
            {
                _main.RemoveFromClassList("hidden");
                // Wait for animation
                await UniTask.Delay(250, cancellationToken: skipAnimationToken).SuppressCancellationThrow();
            }

            await TypewriteAsync(info.Message, _messageLabel, skipAnimationToken);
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
    }
}