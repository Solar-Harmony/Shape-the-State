using System;
using System.Collections.Generic;
using System.Linq;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Input;
using ShapeTheState.Gameplay.Kingdom;
using SolarHarmony.Config;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.Events
{
    public class GameDayCycleController : IInitializable
    {
        [Inject] private DialogueService _dialogues;
        [Inject] private SpeakerMovement _speakerMovement;
        [Inject] private Config _config;
        [Inject] private DialogueConditionService _conditionService;
        [Inject] private KingdomAspectsService _aspectsService;
        [Inject] private SideEffectsService _sideEffects;
        [Inject] private DialogueInputController _dialogueInput;
        [Inject] private GameOutcomeManager _outcome;
        
        private readonly List<IDialogueSideEffect> _dailyEffects = new();
        private const int PeoplePerDay = 3;
        public int CurrentDay { get; private set; } = 1;

        public event Action<int, IReadOnlyList<IDialogueSideEffect>> OnDayOver;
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
            _sideEffects.OnSideEffectExecuted += effect => _dailyEffects.Add(effect);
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
            
            await _aspectsService.AspectsLoaded.Task;
            
            while (true)
            {
                for (int i = 0; i < PeoplePerDay; i++)
                {
                    await ExecDialogueSequence(sequences);
                }

                if (_outcome.IsGameOver)
                    return;
                
                OnDayOver?.Invoke(CurrentDay, _dailyEffects);
                await _dialogueInput.WaitForConfirmAsync();
                OnHideDayRundown?.Invoke();
                
                _dailyEffects.Clear();
                CurrentDay++;
            }
        }

        private async UniTask ExecDialogueSequence(IList<DialogueSequenceSO> sequences)
        {
            if (_config.DoSpeakerAnimation)
                await _speakerMovement.WalkOnScreen();
                
            var validSequences = sequences
                .Where(s => _conditionService.Evaluate(s.Conditions))
                .ToArray();

#if UNITY_EDITOR
            if (DebugOverrideSequences.Count > 0)
            {
                validSequences = DebugOverrideSequences.ToArray();
            }
#endif

            if (validSequences.Length == 0)
            {
                Debug.LogWarning("No dialogue sequence is available in the current conditions.");
                return;
            }

            var randomSequence = validSequences[UnityEngine.Random.Range(0, validSequences.Length)];
            await _dialogues.RunDialogueAsync(randomSequence);
                
            if (_config.DoSpeakerAnimation)
                await _speakerMovement.WalkOffScreen();
        }
    }
}