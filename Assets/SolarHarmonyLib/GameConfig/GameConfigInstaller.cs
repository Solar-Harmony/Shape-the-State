using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Zenject;

namespace SolarHarmony.Config
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Solar Harmony/Game Config")]
    public class GameConfigInstaller : ScriptableObjectInstaller<GameConfigInstaller>
    {
        [Tooltip("References to one ScriptableObject asset per [GameConfig] class. Auto-synced by GameConfigSync; do not edit manually.")]
        public List<ScriptableObject> Configs = new();

        [SerializeField]
        [Tooltip("Folder under Assets/ where per-config ScriptableObject assets are auto-created.")]
        private string _configsFolder = "Assets/_ShapeTheStateAssets/Settings/Configs";

        public string ConfigsFolder => _configsFolder;

        public override void InstallBindings()
        {
            foreach (var config in Configs)
            {
                if (config == null)
                    continue;

                var attribute = config.GetType().GetCustomAttribute<ServiceConfig>();
                if (attribute?.EditorOnly == true)
                    continue;

                Container.Bind(config.GetType()).FromInstance(config).IfNotBound();
            }
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            GameConfigSync.EnsureSynced(this, createMissingAssets: false);
#endif
        }
    }
}
