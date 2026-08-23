using System;
using System.Reflection;
using ShapeTheState.Gameplay;
using ShapeTheState.UI;
using SolarHarmony.Config;
using UnityEngine;
using Zenject;

namespace ShapeTheState
{
    public class GameInstaller : MonoInstaller
    {
        [SerializeField] private ConfigRegistry _configRegistry;

        public override void InstallBindings()
        {
            InstallConfigs();

            GameplayInstaller.Install(Container);
            UIInstaller.Install(Container);
        }

        private void InstallConfigs()
        {
            var service = new ConfigService(
                _configRegistry != null ? _configRegistry.Configs : Array.Empty<ScriptableObject>());
            Container.Bind<ConfigService>().FromInstance(service).AsSingle().NonLazy();

            foreach (var config in service.Configs)
            {
                if (config == null)
                    continue;

                var attribute = config.GetType().GetCustomAttribute<RegisterConfig>();
                if (attribute?.EditorOnly == true)
                    continue;

                Container.Bind(config.GetType()).FromInstance(config).IfNotBound();
            }
        }
    }
}
