using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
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

        private bool _isRunning;

        [Serializable, GameConfig]
        public class Config
        {
            public DialogueSequenceSO[] DialoguePool;
        }
        
        public void Initialize()
        {
            _isRunning = true;
            EventLoop().Forget();
        }

        private const int Delay = 750;

        public async UniTaskVoid EventLoop()
        {
            while (_isRunning)
            {
                if (_config.DialoguePool.Length == 0)
                {
                    Debug.LogError("Dialogue sequence pool is empty, no dialogue will run!");
                    break;
                }

                await _speakerMovement.WalkOnScreen();
                
                var validSequences = _config.DialoguePool
                    .Where(s => _conditionService.Evaluate(s.Conditions))
                    .ToArray();

                if (validSequences.Length == 0)
                {
                    Debug.LogWarning("No dialogue sequence is available in the current conditions.");
                    await UniTask.Delay(Delay);
                    continue;
                }

                var randomSequence = validSequences[UnityEngine.Random.Range(0, validSequences.Length)];
                await _dialogues.RunDialogueAsync(randomSequence);
                await _speakerMovement.WalkOffScreen();
                
                await UniTask.Delay(Delay);
            }
        }
    }
}