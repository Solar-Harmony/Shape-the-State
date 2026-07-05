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
using ShapeTheState.Gameplay.World.SideEffects;
using SolarHarmony.Config;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class GameplayLoopController(
    DayNightCycleController dayNightCycle,
    DialogueInputController dialogueInput,
    DialogueService dialogues,
    GameOutcomeManager outcome,
    GameplayLoopController.Config config,
    SequencePoolService sequencePool,
    SpeakerMovement speakerMovement,
    WorldAttributesService attributesService,
    WorldSideEffectsService sideEffects
) : IInitializable
{
    private readonly List<ISideEffectDefinition> _dailyEffects = [];

    public event Action<int, IReadOnlyList<ISideEffectDefinition>> OnDayOver;
    public event Action OnHideDayRundown;

    [Serializable, GameConfig]
    public class Config
    {
        [BoxGroup("Debug")]
        public bool DoSpeakerAnimation = true;
    }

    public void Initialize()
    {
        sideEffects.OnSideEffectExecuted += effect => _dailyEffects.Add(effect);
        EventLoop().Forget();
    }

    public async UniTaskVoid EventLoop()
    {
        await sequencePool.LoadTask;
        await attributesService.AttributesLoaded.Task;

        while (true)
        {
            foreach (var seq in sequencePool.ConsumeDailySequences())
            {
                await PlayDialogueSequence(seq);
                if (outcome.IsGameOver)
                    break;
            }

            if (outcome.IsGameOver)
                return;

            OnDayOver?.Invoke(dayNightCycle.CurrentDay, _dailyEffects);
            await dialogueInput.WaitForConfirmAsync();
            OnHideDayRundown?.Invoke();

            _dailyEffects.Clear();
            dayNightCycle.AdvanceDay();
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
            using var walkCts = new CancellationTokenSource();
            dialogueInput.WaitForConfirmAndCancelAsync(walkCts).Forget();
            await speakerMovement.WalkOffScreen(walkCts.Token);
            walkCts.Cancel();
        }
    }
}
