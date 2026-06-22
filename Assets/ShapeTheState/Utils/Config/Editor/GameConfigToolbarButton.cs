using UnityEditor.Toolbars;

namespace SolarHarmony.Config.Editor
{
    public static class GameConfigToolbarButton
    {
        [MainToolbarElement("Solar Harmony/Game Config", defaultDockPosition = MainToolbarDockPosition.Left)]
        private static MainToolbarElement CreateAnalysisWindowsBar()
        {
            var entry = new MainToolbarContent("⚙ Game Config", "Open the game config installer asset");
            return new MainToolbarButton(
                entry,
                GameConfigInstallerEditor.OpenGameSettings);
        }
    }
}
