using System;
using System.Threading;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using SolarHarmony.Config;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.Dialogue;

public class SpeechBubble : MonoBehaviour, IDialoguePresenter
{
    [SerializeField]
    private UIDocument _ui;
    
    [Serializable, GameConfig]
    public class TypewriteConfig
    {
        [MeasureUnit("x")] [ArtificeToolkit.Attributes.Range(0.5f, 10f)]
        public float PauseLengthMultiplier = 1.0f;
        
        [MeasureUnit("ms")]
        public int TransitionDuration = 250;
        
        [MeasureUnit("ms")]
        public int DefaultPauseMs = 20;
        
        [MeasureUnit("ms")]
        public int ShortPunctuationPauseMs = 40;
        
        [MeasureUnit("ms")]
        public int MediumPunctuationPauseMs = 80;
        
        [MeasureUnit("ms")]
        public int LongPunctuationPauseMs = 160;
    }
    
    [Inject] private TypewriteConfig _config;
        
    private VisualElement _root;
    private VisualElement _main;
    private VisualElement _choices;
    private Label _speakerLabel; 
    private Label _messageLabel;
    private bool _isActive = false;

    [Inject] private SpeakerMovement _speakerMovement;
        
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

        _main.style.transitionDuration = new StyleList<TimeValue>([new TimeValue(_config.TransitionDuration, TimeUnit.Millisecond)]);
            
        _speakerLabel = _root.Q<Label>("speaker");
        _messageLabel = _root.Q<Label>("message");

        _main.AddToClassList("hidden");
    }

    public async UniTask ShowMessageAsync(MessageInfo info, CancellationToken skipAnimationToken)
    {
        Init();

        Vector3 offset = _speakerMovement.SpeechBubblePositionOffset;
        _main.style.position = Position.Relative;
        _main.style.left = offset.x;
        _main.style.top = -offset.y;

        bool wasActive = _isActive;
        _isActive = true;

        _speakerLabel.text = info.SpeakerName;
        _messageLabel.text = "";

        const int maxChoices = 3;
        if (info.Choices.Length > maxChoices)
            throw new NotSupportedException($"Only {maxChoices} choices supported by speech bubble UI at the moment.");
        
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
            await UniTask.Delay(_config.TransitionDuration, cancellationToken: skipAnimationToken).SuppressCancellationThrow();
        }

        await TypewriteAsync(info.Message, _messageLabel, skipAnimationToken);
    }

    public void HideMessage()
    {
        if (_main == null)
            throw new InvalidOperationException("Speech bubble is not initialized.");
        
        _main.style.position = StyleKeyword.None;
        _main.style.left = StyleKeyword.None;
        _main.style.top = StyleKeyword.None;
        _main.AddToClassList("hidden");
        _isActive = false;
    }

    private async UniTask TypewriteAsync(string message, Label messageLabel, CancellationToken skipAnimationToken)
    {
        bool mouthOpen = false;

        for (int i = 0; i < message.Length; i++)
        {
            if (skipAnimationToken.IsCancellationRequested)
                break;
                
            string visible = message[..(i + 1)];
            string hidden = message[(i + 1)..];
            messageLabel.text = $"{visible}<color=#00000000>{hidden}</color>";

            if (IsPhoneticPause(message[i]))
            {
                if (mouthOpen)
                {
                    mouthOpen = false;
                    _speakerMovement.SetMouthOpen(false);
                }
            }
            else if (!mouthOpen && IsPhoneticMouthOpen(message[i]))
            {
                mouthOpen = true;
                _speakerMovement.SetMouthOpen(true);
            }

            int charDelay = message[i] switch
            {
                '.' or '!' or '?' => _config.LongPunctuationPauseMs,
                ';' or ':' => _config.MediumPunctuationPauseMs,
                ',' => _config.ShortPunctuationPauseMs,
                _ => _config.DefaultPauseMs
            };

            int delayMs = Mathf.RoundToInt(charDelay * _config.PauseLengthMultiplier);
            await UniTask.Delay(delayMs, cancellationToken: skipAnimationToken).SuppressCancellationThrow();
        }

        if (mouthOpen)
            _speakerMovement.SetMouthOpen(false);
        
        messageLabel.text = message;
    }

    private static bool IsPhoneticMouthOpen(char c)
    {
        return c is 'a' or 'e' or 'i' or 'o' or 'u' or 'y'
            or 'A' or 'E' or 'I' or 'O' or 'U' or 'Y';
    }

    private static bool IsPhoneticPause(char c)
    {
        return c is ' ' or '.' or ',' or '!' or '?' or ';' or ':';
    }
}