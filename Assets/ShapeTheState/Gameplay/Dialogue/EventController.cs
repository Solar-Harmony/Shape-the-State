using System;
using System.Collections.Generic;
using System.Linq;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Kingdom;
using SolarHarmony.Config;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Events
{
    public class EventController : IInitializable
    {
        [Inject] private DialogueService _dialogues;
        [Inject] private SpeakerMovement _speakerMovement;
        [Inject] private Config _config;
        [Inject] private DialogueConditionService _conditionService;
        [Inject] private KingdomAspectsService _aspectsService;


        private bool _isRunning;

        [Serializable, GameConfig]
        public class Config
        {
            [BoxGroup("Debug")]
            public bool DoSpeakerAnimation = true;
            public DialogueSequenceSO[] DialoguePool;
        }
        
#if UNITY_EDITOR
        public static List<DialogueSequenceSO> DebugOverrideSequences = new();
#endif

        public void Initialize()
        {
            _isRunning = true; 
            EventLoop().Forget();
        }

        private const int Delay = 750;

        public async UniTaskVoid EventLoop()
        {
            await _aspectsService.AspectsLoaded.Task;
            
            while (_isRunning)
            {
                if (_config.DialoguePool.Length == 0)
                {
                    Debug.LogError("Dialogue sequence pool is empty, no dialogue will run!");
                    break;
                }
                
                if (_config.DoSpeakerAnimation)
                    await _speakerMovement.WalkOnScreen();
                
                var validSequences = _config.DialoguePool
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
                    await UniTask.Delay(Delay);
                    continue;
                }

                var randomSequence = validSequences[UnityEngine.Random.Range(0, validSequences.Length)];
                await _dialogues.RunDialogueAsync(randomSequence);
                
                if (_config.DoSpeakerAnimation)
                    await _speakerMovement.WalkOffScreen();
                
                await UniTask.Delay(Delay);
            }
        }
    }
}