using System;
using System.Threading.Tasks;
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
            _ = EventLoop();
        }

        public async Task EventLoop()
        {
            while (_isRunning)
            {
                if (_config.DialoguePool.Length == 0)
                {
                    Debug.LogWarning("The dialogue sequence pool is empty, no dialogue will run!");
                }
                
                if (_config.DialoguePool is { Length: > 0 })
                {
                    var randomSequence = _config.DialoguePool[UnityEngine.Random.Range(0, _config.DialoguePool.Length)];
                    Debug.Log("Playing dialogue sequence: " + randomSequence);
                    await _dialogues.RunDialogue(randomSequence);
                }

                // Wait between events
                await Task.Delay(2000);
            }
        }
    }
}