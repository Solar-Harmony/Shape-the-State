#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SolarHarmony.Config
{
    /// <summary>
    /// Keeps [GameConfig] ScriptableObject assets and the GameConfigInstaller registry in sync.
    ///
    /// Auto-discovery contract (see AGENTS.md): "DO NOT manually add configs to the asset."
    /// - New [GameConfig] classes get a ScriptableObject asset created automatically.
    /// - Assets whose class no longer has [GameConfig] are removed from the registry,
    ///   but their files are NEVER deleted — data is preserved for manual recovery.
    ///
    /// Trigger notes (Domain Reload is OFF in this project): [DidReloadScripts] and
    /// [InitializeOnLoad] do not re-fire after a compile, so sync is driven from
    /// AssetPostprocessor.OnPostprocessAllAssets (new .cs imported) + OnValidate on the
    /// master + explicit menu items, never from a domain-reload callback.
    /// </summary>
    public static class GameConfigSync
    {
        public const string DefaultConfigsFolder = "Assets/_ShapeTheStateAssets/Settings/Configs";

        private static bool _isSyncing;

        public static IEnumerable<GameConfigInstaller> FindAllMasters()
        {
            var guids = AssetDatabase.FindAssets("t:GameConfigInstaller");
            foreach (var guid in guids)
            {
                var master = AssetDatabase.LoadAssetAtPath<GameConfigInstaller>(AssetDatabase.GUIDToAssetPath(guid));
                if (master != null)
                    yield return master;
            }
        }

        /// <param name="createMissingAssets">
        /// true: create a ScriptableObject asset for every [GameConfig] type (post-import / menu).
        /// false: only repair the registry list against existing assets (safe from OnValidate).
        /// </param>
        public static void EnsureSynced(GameConfigInstaller master, bool createMissingAssets)
        {
            if (_isSyncing || master == null)
                return;

            var configTypes = TypeCache.GetTypesWithAttribute<GameConfigAttribute>()
                .Where(t => !t.IsAbstract && !t.IsGenericType && typeof(ScriptableObject).IsAssignableFrom(t))
                .ToList();

            _isSyncing = true;
            try
            {
                bool changed = false;

                foreach (var type in configTypes)
                {
                    var asset = FindOrCreateAsset(master, type, createMissingAssets);
                    if (asset != null && !master.Configs.Contains(asset))
                    {
                        master.Configs.Add(asset);
                        changed = true;
                    }
                }

                for (int i = master.Configs.Count - 1; i >= 0; i--)
                {
                    var config = master.Configs[i];
                    if (config == null || !Attribute.IsDefined(config.GetType(), typeof(GameConfigAttribute)))
                    {
                        master.Configs.RemoveAt(i);
                        changed = true;
                    }
                }

                if (changed)
                {
                    EditorUtility.SetDirty(master);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[GameConfigSync] Failed to sync {master.name}: {e.Message}");
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private static ScriptableObject FindOrCreateAsset(GameConfigInstaller master, Type type, bool createMissingAssets)
        {
            string folder = master != null && !string.IsNullOrEmpty(master.ConfigsFolder)
                ? master.ConfigsFolder
                : DefaultConfigsFolder;

            string assetPath = $"{folder}/{type.Name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
            if (existing != null)
                return existing;

            if (!createMissingAssets)
                return null;

            EnsureFolder(folder);

            ScriptableObject instance;
            try
            {
                instance = ScriptableObject.CreateInstance(type);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GameConfigSync] Failed to create instance of {type}: {e.Message}");
                return null;
            }

            AssetDatabase.CreateAsset(instance, assetPath);
            return instance;
        }

        internal static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            int lastSlash = folderPath.LastIndexOf('/');
            string parent = folderPath.Substring(0, lastSlash);
            string leaf = folderPath.Substring(lastSlash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
