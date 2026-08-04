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
    private Label _speakerLabel; 
    private Label _messageLabel;
    private Label _continuePrompt;
    private bool _isActive = false;

    [Inject] private SpeakerMovement _speakerMovement;
    [Inject] private PlayerChoices _playerChoices;
        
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
        Debug.Assert(_main != null);

        _main.style.transitionDuration = new StyleList<TimeValue>([new TimeValue(_config.TransitionDuration, TimeUnit.Millisecond)]);
            
        _speakerLabel = _root.Q<Label>("speaker");
        _messageLabel = _root.Q<Label>("message");
        _continuePrompt = _root.Q<Label>("continuePrompt");

        _main.AddToClassList("hidden");
    }

    public async UniTask ShowMessageAsync(DialogueLineVM info, CancellationToken skipAnimationToken)
    {
        Init();

        bool wasActive = _isActive;
        _isActive = true;

        _speakerLabel.text = info.SpeakerName;
        _messageLabel.text = "";
        _continuePrompt.text = "Enter to skip";

        _playerChoices.ShowChoices(info.Choices);

        if (!wasActive)
        {
            _main.RemoveFromClassList("hidden");
            await UniTask.Delay(_config.TransitionDuration, cancellationToken: skipAnimationToken).SuppressCancellationThrow();
        }

        await TypewriteAsync(info.Message, _messageLabel, skipAnimationToken);
        _continuePrompt.text = info.Choices.Length > 0 ? "Waiting for choice..." : "Enter to continue";
    }

    public void HideMessage()
    {
        if (_main == null)
            throw new InvalidOperationException("Speech bubble is not initialized.");
        
        _main.AddToClassList("hidden");
        _playerChoices.HideChoices();
        _isActive = false;
    }

    public void UpdateChoices(string[] choices)
    {
        _playerChoices.ShowChoices(choices);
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