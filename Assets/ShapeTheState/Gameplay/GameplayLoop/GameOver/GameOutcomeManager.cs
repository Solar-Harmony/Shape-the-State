using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Utils.Maths;
using SolarHarmony.Config;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class GameOutcomeManager(
    WorldAttributesService attributes,
    GameOutcomeManager.Config config,
    SerializedComparator comparator
) : IInitializable, IDisposable
{
    [Serializable, GameConfig]
    public class Config
    {
        [ForceArtifice]
        public List<GameOverCondition> GameOverConditions = [];
    }

    public bool IsGameOver { get; private set; } = false;

    private readonly Dictionary<WorldAttributeSO, List<GameOverCondition>> _gameOverConditions = new();

    public delegate void GameOverDelegate(GameOutcome outcome, string reason);
    public event GameOverDelegate OnGameOver;
    
    public void GameOver(GameOutcome outcome, string reason)
    {
        IsGameOver = true;
        OnGameOver?.Invoke(outcome, reason);
    }

    public void Initialize()
    {
        if (config.GameOverConditions.Count == 0)
        {
            Debug.LogWarning("No game over conditions defined in config!");
        }
        
        foreach (var condition in config.GameOverConditions)
        {
            if (_gameOverConditions.ContainsKey(condition.Aspect))
            {
                _gameOverConditions[condition.Aspect].Add(condition);
            }
            else
            {
                _gameOverConditions.Add(condition.Aspect, [condition]);
            }
        }

        attributes.OnAttributeModified += OnAttributeModified;
    }

    private void OnAttributeModified(WorldAttributeSO aspect, int newValue)
    {
        _gameOverConditions.TryGetValue(aspect, out var conditions);

        if (conditions == null) return;

        foreach (var condition in conditions)
        {
            bool isGameOver = comparator.Compare(newValue, condition.Operator, condition.TargetValue);
            if (isGameOver)
            {
                GameOver(condition.Outcome, condition.Reason.GetLocalizedString());
            }
        }
    }
    
    public void Dispose()
    {
        attributes.OnAttributeModified -= OnAttributeModified;
    }
}