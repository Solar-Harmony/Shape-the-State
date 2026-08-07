using System;
using System.Collections.Generic;
using System.Threading;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop.Scheduler;
using ShapeTheState.Gameplay.Input;
using ShapeTheState.Gameplay.Milestone;
using ShapeTheState.Gameplay.World.Attributes;
using SolarHarmony.Config;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class GameplayLoopController(
    DayNightCycleController dayNightCycle,
    TimeOfDayService timeOfDayService,
    PlayerChoiceInputController dialogueInput,
    DialoguePlayer dialogues,
    GameOutcomeManager outcome,
    GameplayLoopController.Config config,
    DialogueSequencePool sequences,
    SpeakerMovement speakerMovement,
    WorldAttributesService attributesService,
    DailyAttributeBonusService dailyBonus,
    SequenceDayScheduler scheduler,
    KingdomViewModeService kingdomViewMode,
    MilestoneScheduler milestoneScheduler
) : IInitializable
{
    public event Action<int> OnDayEnd;
    public event Action OnDayEndAcknowledged;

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
        await sequences.LoadTask;
        await attributesService.AttributesLoaded.Task;

        while (true)
        {
            var sequencesToProcess = new Queue<DialogueSequenceSO>(sequences.BuildDailySequences());
            while (sequencesToProcess.Count > 0)
            {
                var sequence = sequencesToProcess.Dequeue();
                
                // only relevant for visual feedback
                if (sequencesToProcess.Count == 0)
                    timeOfDayService.SetPhase(TimeOfDayPhase.Twilight);
                else if (sequencesToProcess.Count == 1 && timeOfDayService.CurrentPhase != TimeOfDayPhase.Twilight)
                    timeOfDayService.SetPhase(TimeOfDayPhase.Sunset);

                await PlayDialogueSequence(sequence);
                if (outcome.IsGameOver)
                    return;
                
                // the played sequence might have side effects that scheduled sequences for the same day
                // see ScheduleSequenceEffect
#if UNITY_EDITOR
                if (DialogueSequencePool.DebugOverrideSequences.Count > 0)
                {
                    continue;
                }
#endif
                
                foreach (var subSequence in scheduler.ConsumeDailySchedule())
                {
                    sequencesToProcess.Enqueue(subSequence);
                }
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
        milestoneScheduler.ConsumeDailySchedule();
        dailyBonus.ApplyDailyBonuses();

        timeOfDayService.SetPhase(TimeOfDayPhase.Night);

        await kingdomViewMode.EnterKingdomViewAsync();
        OnDayEnd?.Invoke(dayNightCycle.CurrentDay);
        await dialogueInput.WaitForConfirmAsync();
        OnDayEndAcknowledged?.Invoke();
        await kingdomViewMode.EnterThroneRoomAsync();

        await timeOfDayService.CycleToDay();
        dayNightCycle.AdvanceDay();
    }
}
