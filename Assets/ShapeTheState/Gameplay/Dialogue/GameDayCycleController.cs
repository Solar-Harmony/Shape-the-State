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
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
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
            if (_config.DialoguePool.Length == 0)
            {
                Debug.LogError("Dialogue sequence pool is empty, no dialogue will run!");
                return;
            }
            
            _isRunning = true; 
            EventLoop().Forget();
        }

        private const int Delay = 750;
        private const int PeoplePerDay = 3;

        private int _day = 1;

        public async UniTaskVoid EventLoop()
        {
            await _aspectsService.AspectsLoaded.Task;
            
            while (_isRunning)
            {
                for (int i = 0; i < PeoplePerDay; i++)
                {
                    await ExecDialogueSequence();
                }
            }
        }

        private async UniTask ExecDialogueSequence()
        {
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
                return;
            }

            var randomSequence = validSequences[UnityEngine.Random.Range(0, validSequences.Length)];
            await _dialogues.RunDialogueAsync(randomSequence);
                
            if (_config.DoSpeakerAnimation)
                await _speakerMovement.WalkOffScreen();
                
            await UniTask.Delay(Delay);
        }
    }
}