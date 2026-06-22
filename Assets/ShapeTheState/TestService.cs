using System;
using SolarHarmony.Config;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Config
{
    public class TestService : IInitializable
    {
        [Serializable, GameConfig]
        public class Config
        {
            public string Test = "sdfsdfsdfsd";
        }
        
        [Inject] private Config _config;
        
        public void Initialize()
        {
            Debug.Log("fuck you");
            Debug.Log(_config.Test);
        }
    }
}