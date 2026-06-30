using System;
using System.Collections.Generic;
using System.Linq;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.Input;
using ShapeTheState.Gameplay.World;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Gameplay.World.SideEffects;
using SolarHarmony.Config;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class GameplayLoopController(
    DialogueService dialogues,
    SpeakerMovement speakerMovement,
    GameplayLoopController.Config config,
    WorldConditionsService conditionService,
    WorldAttributesService attributesService,
    WorldSideEffectsService sideEffects,
    DialogueInputController dialogueInput,
    GameOutcomeManager outcome
) : IInitializable
{
    private readonly List<ISideEffectDefinition> _dailyEffects = [];
    private const int PeoplePerDay = 3;
    public int CurrentDay { get; private set; } = 1;

    public event Action<int, IReadOnlyList<ISideEffectDefinition>> OnDayOver;
    public event Action OnHideDayRundown;

    [Serializable, GameConfig]
    public class Config
    {
        [BoxGroup("Debug")]
        public bool DoSpeakerAnimation = true;
    }
        
#if UNITY_EDITOR
    public static List<DialogueSequenceSO> DebugOverrideSequences = new();
#endif

    public void Initialize()
    {
        sideEffects.OnSideEffectExecuted += effect => _dailyEffects.Add(effect);
        EventLoop().Forget();
    }

    public async UniTaskVoid EventLoop()
    {
        IList<DialogueSequenceSO> sequences = await Addressables.LoadAssetsAsync<DialogueSequenceSO>("DialogueSequence");

        if (sequences.Count == 0)
        {
            Debug.LogError("Dialogue sequence pool is empty, no dialogue will run!");
            return;
        }
            
        await attributesService.AspectsLoaded.Task;
            
        while (true)
        {
            for (int i = 0; i < PeoplePerDay; i++)
            {
                await ExecDialogueSequence(sequences);
            }

            if (outcome.IsGameOver)
                return;
                
            OnDayOver?.Invoke(CurrentDay, _dailyEffects);
            await dialogueInput.WaitForConfirmAsync();
            OnHideDayRundown?.Invoke();
                
            _dailyEffects.Clear();
            CurrentDay++;
        }
    }

    private IList<DialogueSequenceSO> GetAvailableSequences(IList<DialogueSequenceSO> sequences)
    {
        return sequences
            .Where(s => conditionService.Evaluate(s.Conditions))
            .ToArray();
    }

    private async UniTask ExecDialogueSequence(IList<DialogueSequenceSO> sequences)
    {
        if (config.DoSpeakerAnimation)
            await speakerMovement.WalkOnScreen();

        var validSequences = GetAvailableSequences(sequences);

#if UNITY_EDITOR
        if (DebugOverrideSequences.Count > 0)
        {
            validSequences = DebugOverrideSequences.ToArray();
        }
#endif

        if (validSequences.Count == 0)
        {
            Debug.LogWarning("No dialogue sequence is available in the current conditions.");
            return;
        }

        var randomSequence = validSequences[UnityEngine.Random.Range(0, validSequences.Count)];
        await dialogues.RunDialogueAsync(randomSequence);
                
        if (config.DoSpeakerAnimation)
            await speakerMovement.WalkOffScreen();
    }
}