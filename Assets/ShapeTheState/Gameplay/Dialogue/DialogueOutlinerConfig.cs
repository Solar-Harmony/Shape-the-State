using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue;

[RegisterConfig("Debug", editorOnly: true)]
public class DialogueOutlinerConfig : ScriptableObject
{
    [Tooltip("Folder (relative to Assets/) where new dialogue sequences are created. Must already exist.")]
    [ValidateInput(nameof(ValidateSequencesFolder), "Folder does not exist under Assets.")]
    public string SequencesFolder = "_ShapeTheStateAssets/Dialogue/Sequences";

    private bool ValidateSequencesFolder()
    {
#if UNITY_EDITOR
        return !string.IsNullOrEmpty(SequencesFolder) &&
               UnityEditor.AssetDatabase.IsValidFolder("Assets/" + SequencesFolder);
#else
        return !string.IsNullOrEmpty(SequencesFolder);
#endif
    }
}
