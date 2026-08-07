using System;
using System.Threading;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using SolarHarmony.Config;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.Dialogue;

public class SpeechBubbleView : MonoUI
{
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

    private VisualElement _main;
    private Label _speakerLabel;
    private Label _messageLabel;
    private Label _continuePrompt;

    protected override void BindElements(VisualElement root)
    {
        _main = root.Q<VisualElement>("main");
        Debug.Assert(_main != null);

        _main.style.transitionDuration = new StyleList<TimeValue>([new TimeValue(_config.TransitionDuration, TimeUnit.Millisecond)]);

        _speakerLabel = root.Q<Label>("speaker");
        _messageLabel = root.Q<Label>("message");
        _continuePrompt = root.Q<Label>("continuePrompt");

        Content = _main;
        _main.AddToClassList("hidden");
    }

    public async UniTask ShowMessageAsync(DialogueLineViewData data, CancellationToken skipAnimationToken, Action<bool> onMouthOpen)
    {
        bool wasActive = !_main.ClassListContains("hidden");

        _speakerLabel.text = data.SpeakerName;
        _messageLabel.text = "";
        _continuePrompt.text = data.SkipPrompt;

        if (!wasActive)
        {
            Show();
            await UniTask.Delay(_config.TransitionDuration, cancellationToken: skipAnimationToken).SuppressCancellationThrow();
        }

        await TypewriteAsync(data.Message, _messageLabel, skipAnimationToken, onMouthOpen);
        _continuePrompt.text = data.Choices.Length > 0 ? data.WaitingPrompt : data.ContinuePrompt;
    }

    public void HideMessage()
    {
        Hide();
    }

    private async UniTask TypewriteAsync(string message, Label messageLabel, CancellationToken skipAnimationToken, Action<bool> onMouthOpen)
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
                    onMouthOpen?.Invoke(false);
                }
            }
            else if (!mouthOpen && IsPhoneticMouthOpen(message[i]))
            {
                mouthOpen = true;
                onMouthOpen?.Invoke(true);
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
            onMouthOpen?.Invoke(false);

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
