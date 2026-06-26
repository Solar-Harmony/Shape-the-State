using System;
using System.Collections.Generic;
using System.Linq;
using SolarHarmony.Config;
using Zenject;

namespace ShapeTheState.Gameplay.Kingdom
{
    public class GameOutcomeManager : IInitializable
    {
        [Inject] private KingdomAspectsService _aspects;

        [Serializable, GameConfig]
        public class Config
        {
            public GameOverCondition[] GameOverConditions;
        }

        public bool IsGameOver { get; private set; } = false;

        [Inject] private Config _config;
        
        // TODO: we need to do this often. store the data better?
        private readonly Dictionary<KingdomAspectSO, List<GameOverCondition>> _gameOverConditions = new();

        public delegate void GameOverDelegate(GameOutcome outcome, string reason);
        public event GameOverDelegate OnGameOver;

        public void Initialize()
        {
            foreach (var condition in _config.GameOverConditions)
            {
                if (_gameOverConditions.ContainsKey(condition.Aspect))
                {
                    _gameOverConditions[condition.Aspect].Add(condition);
                }
                else
                {
                    _gameOverConditions.Add(condition.Aspect, new List<GameOverCondition> { condition });
                }
            }
            
            _aspects.OnAspectChanged += (aspect, newValue) =>
            {
                _gameOverConditions.TryGetValue(aspect, out var conditions);

                if (conditions == null)
                    return;
                
                foreach (var condition in conditions)
                {
                    bool isVictory = condition.Outcome == GameOutcome.Victory && newValue >= condition.TargetValue;
                    bool isDefeat = condition.Outcome == GameOutcome.Defeat && newValue <= condition.TargetValue;

                    if (isVictory || isDefeat)
                    {
                        OnGameOver?.Invoke(condition.Outcome, condition.Reason);
                        IsGameOver = true;
                    }
                }
            };
        }
    }
}