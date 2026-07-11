using System;
using System.Collections.Generic;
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
    TimeOfDayService timeOfDayService,
    DialogueInputController dialogueInput,
    DialoguePlayer dialogues,
    GameOutcomeManager outcome,
    GameplayLoopController.Config config,
    DialogueSequencePool sequences,
    SpeakerMovement speakerMovement,
    WorldAttributesService attributesService,
    DailyAttributeBonusService dailyBonus
) : IInitializable
{
    public event Action<int> OnDayEnd;
    public event Action OnHideDayRundown;

    [Serializable, GameConfig]
    public class Config
    {
        [BoxGroup("Debug")]
        public bool DoSpeakerAnimation = true;
        [BoxGroup("Timing")]
        public float CycleToDayDuration = 4f;
    }

    public void Initialize()
    {
        EventLoop().Forget();
    }

    public async UniTaskVoid EventLoop()
    {
        await sequences.LoadTask;
        await attributesService.AttributesLoaded.Task;

        while (true)
        {
            var dailySequences = new List<DialogueSequenceSO>(sequences.ConsumeDailySequences());
            for (int i = 0; i < dailySequences.Count; i++)
            {
                if (i == dailySequences.Count - 1)
                    timeOfDayService.SetPhase(TimeOfDayPhase.Sunset);

                await PlayDialogueSequence(dailySequences[i]);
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

        timeOfDayService.SetPhase(TimeOfDayPhase.Twilight);

        OnDayEnd?.Invoke(dayNightCycle.CurrentDay);
        await dialogueInput.WaitForConfirmAsync();
        OnHideDayRundown?.Invoke();

        await timeOfDayService.CycleToDay(config.CycleToDayDuration);
        dayNightCycle.AdvanceDay();
    }
}
