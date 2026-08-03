using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ArtificeToolkit.Editor;
using ArtificeToolkit.Editor.Resources;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.GameplayEditor.Dialogue;

public class Artifice_ValidatorModule_GatedChoiceFallback : Artifice_ValidatorModule
{
    public override string DisplayName { get; protected set; } = "[Dialogue] Gated Choice Fallback";

    private static readonly Sprite ErrorIcon = Artifice_SCR_CommonResourcesHolder.instance.ErrorIcon;

    public override IEnumerator ValidateCoroutine(List<GameObject> _)
    {
        string[] searchFolders = ModuleConfiguration.assetPathsToInclude.ToArray();
        foreach (var guid in AssetDatabase.FindAssets("t:DialogueSequenceSO", searchFolders))
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            var sequence = AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(assetPath);
            if (sequence == null)
                continue;

            ValidateSequence(sequence, assetPath);
            yield return null;
        }
    }

    private void ValidateSequence(DialogueSequenceSO sequence, string assetPath)
    {
        foreach (var line in sequence.Lines)
        {
            if (line.Choices.Count == 0)
                continue;

            bool allGated = true;
            foreach (var choice in line.Choices)
            {
                if (!choice.RequireSkillCheck)
                {
                    allGated = false;
                    break;
                }
            }

            if (!allGated)
                continue;

            Logs.Add(new Artifice_Validator.ValidatorLog(
                ErrorIcon,
                $"{sequence.name}: line has every choice behind a skill check. A failed check skips all outcomes - add a non-gated fallback choice.",
                LogType.Error,
                GetType(),
                sequence,
                assetPath
            ));
        }
    }
}
