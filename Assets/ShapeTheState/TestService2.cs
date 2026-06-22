using System;
using SolarHarmony.Config;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Config
{
    public class TestService2 : IInitializable
    {
        [Serializable, GameConfig]
        public class Config
        {
            public float Faggotness = 67.0f;
            public int Bruh = 34;
            public float Stupitidy = 67.0f;
            public float IQ = 67.0f;
        }
        
        [Inject] private Config _config;
        
        public void Initialize()
        {
            Debug.Log("fuck you");
            Debug.Log(_config.IQ);
        }
    }
}