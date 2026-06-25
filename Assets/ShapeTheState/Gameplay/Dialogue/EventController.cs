using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using SolarHarmony.Config;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Events
{
    public class EventController : IInitializable
    {
        [Inject] private DialogueService _dialogues;
        [Inject] private Config _config;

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

        public async UniTaskVoid EventLoop()
        {
            while (_isRunning)
            {
                Debug.Assert(_config.DialoguePool.Length > 0, "The dialogue sequence pool is empty, no dialogue will run!");
                
                var randomSequence = _config.DialoguePool[UnityEngine.Random.Range(0, _config.DialoguePool.Length)];
                await _dialogues.RunDialogueAsync(randomSequence);

                await UniTask.Delay(750);
            }
        }
    }
}