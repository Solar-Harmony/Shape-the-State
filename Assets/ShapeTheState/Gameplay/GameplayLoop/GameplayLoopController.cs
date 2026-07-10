using System;
using System.Threading;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.Input;
using ShapeTheState.Gameplay.World.Attributes;
using SolarHarmony.Config;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class GameplayLoopController(
    DayNightCycleController dayNightCycle,
    DialogueInputController dialogueInput,
    DialoguePlayer dialogues,
    GameOutcomeManager outcome,
    GameplayLoopController.Config config,
    DialogueSequencePool sequenceses,
    SpeakerMovement speakerMovement,
    WorldAttributesService attributesService,
    DailyAttributeBonusService dailyBonus
) : IInitializable
{
    public event Action<int> OnDayStart;
    public event Action<int> OnDayEnd;
    public event Action OnHideDayRundown;

    [Serializable, GameConfig]
    public class Config
    {
        [BoxGroup("Debug")]
        public bool DoSpeakerAnimation = true;
    }

    public void Initialize()
    {
        EventLoop().Forget();
    }

    public async UniTaskVoid EventLoop()
    {
        await sequenceses.LoadTask;
        await attributesService.AttributesLoaded.Task;

        while (true)
        {
            OnDayStart?.Invoke(dayNightCycle.CurrentDay);

            foreach (var seq in sequenceses.ConsumeDailySequences())
            {
                await PlayDialogueSequence(seq);
                if (outcome.IsGameOver)
                    return;
            }

            await NextDay();
        }
    }

    private async UniTask PlayDialogueSequence(DialogueSequenceSO sequence)
    {
        speakerMovement.UpdateSpeakerVisuals(sequence.SpeakerSO);

        if (config.DoSpeakerAnimation)
        {
            using var walkCts = new CancellationTokenSource();
            dialogueInput.WaitForConfirmAndCancelAsync(walkCts).Forget();
            await speakerMovement.WalkOnScreen(walkCts.Token);
            walkCts.Cancel();
        }

        await dialogues.PlayDialogueAsync(sequence);

        if (config.DoSpeakerAnimation && !outcome.IsGameOver)
        {
            using var animationCts = new CancellationTokenSource();
            dialogueInput.WaitForConfirmAndCancelAsync(animationCts).Forget();
            await speakerMovement.WalkOffScreen(animationCts.Token);
            animationCts.Cancel();
        }
    }

    private async UniTask NextDay()
    {
        attributesService.CaptureDailySnapshot();
        dailyBonus.ApplyDailyBonuses();
        
        OnDayEnd?.Invoke(dayNightCycle.CurrentDay);
        await dialogueInput.WaitForConfirmAsync();
        OnHideDayRundown?.Invoke();
        
        dayNightCycle.AdvanceDay();
    }
}
