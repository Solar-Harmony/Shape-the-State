using System.Linq;
using UnityEditor;

namespace SolarHarmony.Config.Editor
{
    /// <summary>
    /// Drives GameConfigSync when script files change (the reliable trigger with
    /// Domain Reload OFF, since [DidReloadScripts] does not re-fire after compiles).
    /// </summary>
    public class GameConfigAssetPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            bool anyScriptChanged =
                importedAssets.Any(p => p.EndsWith(".cs")) ||
                deletedAssets.Any(p => p.EndsWith(".cs")) ||
                movedAssets.Any(p => p.EndsWith(".cs"));

            if (!anyScriptChanged)
                return;

            foreach (var master in ConfigRegistrySync.FindAllMasters())
            {
                ConfigRegistrySync.EnsureSynced(master, createMissingAssets: true);
            }
        }
    }
}
