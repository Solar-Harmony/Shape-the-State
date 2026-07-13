using System.Collections.Generic;
using System.Linq;
using System.Text;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.GameplayEditor.Localization;

/// <summary>
/// One-shot repair tool for a specific corruption: every dialogue line list was
/// concatenated with a copy of itself, so each sequence's <c>Lines</c> ended up as
/// <c>[A, B, C, A, B, C]</c>. The first half references the correct "Dialogues"
/// collection while the duplicated second half references the buggy "Dialogue" one.
///
/// This tool detects the exact doubled pattern (a list whose second half positionally
/// mirrors its first half, by prompt key and source text) and truncates it back to the
/// first half — keeping the correct references and discarding the duplicates. It runs
/// recursively so any doubled <c>FollowUpLines</c> lists are fixed too.
///
/// Choices and special prompts are inline within a line, so they are removed together
/// with their duplicated parent line and need no separate handling.
/// </summary>
public static class FixDuplicatedDialogueLines
{
    [MenuItem("Shape the State/Localization/Fix Duplicated Dialogue Lines")]
    public static void Fix()
    {
        var sequenceGuids = AssetDatabase.FindAssets("t:DialogueSequenceSO");
        if (sequenceGuids.Length == 0)
        {
            EditorUtility.DisplayDialog("Fix Duplicated Lines", "No DialogueSequenceSO assets found.", "OK");
            return;
        }

        var affected = new List<string>();
        int sequencesFixed = 0;
        int linesRemoved = 0;

        try
        {
            for (int s = 0; s < sequenceGuids.Length; s++)
            {
                var path = AssetDatabase.GUIDToAssetPath(sequenceGuids[s]);
                var sequence = AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(path);
                if (sequence == null) continue;

                if (EditorUtility.DisplayCancelableProgressBar(
                        "Fixing Duplicated Lines",
                        $"{sequence.name} ({s + 1}/{sequenceGuids.Length})",
                        (float)(s + 1) / sequenceGuids.Length))
                {
                    Debug.LogWarning("[FixDuplicates] Cancelled by user.");
                    return;
                }

                int removed = DeduplicateLineList(sequence.Lines);
                if (removed > 0)
                {
                    Undo.RecordObject(sequence, "Fix Duplicated Dialogue Lines");
                    EditorUtility.SetDirty(sequence);
                    sequencesFixed++;
                    linesRemoved += removed;
                    affected.Add($"{sequence.name} (-{removed} lines)");
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Debug.Log($"[FixDuplicates] Done. {sequencesFixed} sequences fixed, {linesRemoved} duplicate lines removed.");

        var sb = new StringBuilder();
        sb.AppendLine($"Sequences scanned: {sequenceGuids.Length}");
        sb.AppendLine($"Sequences fixed: {sequencesFixed}");
        sb.AppendLine($"Duplicate lines removed: {linesRemoved}");

        if (affected.Count > 0)
        {
            sb.AppendLine();
            const int maxShown = 30;
            for (int i = 0; i < affected.Count && i < maxShown; i++)
                sb.AppendLine($"  • {affected[i]}");
            if (affected.Count > maxShown)
                sb.AppendLine($"  … and {affected.Count - maxShown} more (see Console).");
        }

        EditorUtility.DisplayDialog("Fix Complete", sb.ToString(), "OK");
    }

    /// <summary>
    /// If <paramref name="lines"/> is an exact self-concatenation ([A,B,..,A,B,..]),
    /// removes the mirrored second half. Then recurses into the kept lines' follow-ups.
    /// Returns the total number of lines removed.
    /// </summary>
    private static int DeduplicateLineList(List<DialogueLine> lines)
    {
        int removed = 0;

        if (IsDoubled(lines))
        {
            int half = lines.Count / 2;
            lines.RemoveRange(half, lines.Count - half);
            removed += half;
        }

        // Recurse into follow-up line lists of whatever remains.
        foreach (var line in lines)
        {
            if (line?.Choices == null) continue;

            foreach (var choice in line.Choices)
            {
                if (choice?.FollowUpLines == null) continue;
                removed += DeduplicateLineList(choice.FollowUpLines);
            }
        }

        return removed;
    }

    /// <summary>
    /// True when the list has an even, non-zero length and every item in the first half
    /// is equivalent to the item at the same offset in the second half.
    /// </summary>
    private static bool IsDoubled(List<DialogueLine> lines)
    {
        if (lines == null || lines.Count < 2 || lines.Count % 2 != 0)
            return false;

        int half = lines.Count / 2;
        for (int i = 0; i < half; i++)
        {
            if (!AreLinesEquivalent(lines[i], lines[i + half]))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Structural equivalence used to recognise the duplication artifact. Compares the
    /// prompt key and original source text of the lines and, recursively, their choices.
    /// The collection name is deliberately ignored (that is exactly what differs between
    /// the correct and duplicated halves).
    /// </summary>
    private static bool AreLinesEquivalent(DialogueLine a, DialogueLine b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a == null || b == null) return false;

        if (!PromptsEquivalent(a.Prompt, a.Prompt_Old, b.Prompt, b.Prompt_Old))
            return false;

        int aChoices = a.Choices?.Count ?? 0;
        int bChoices = b.Choices?.Count ?? 0;
        if (aChoices != bChoices) return false;

        for (int i = 0; i < aChoices; i++)
        {
            var ca = a.Choices[i];
            var cb = b.Choices[i];
            if (ca == null || cb == null)
            {
                if (ca != cb) return false;
                continue;
            }

            if (!PromptsEquivalent(ca.Prompt, ca.Prompt_Old, cb.Prompt, cb.Prompt_Old))
                return false;
        }

        return true;
    }

    private static bool PromptsEquivalent(LocalizedString a, string aOld, LocalizedString b, string bOld)
    {
        if (GetKey(a) != GetKey(b)) return false;
        return string.Equals(aOld, bOld);
    }

    private static string GetKey(LocalizedString localized)
    {
        if (localized == null || localized.IsEmpty) return string.Empty;
        return localized.TableEntryReference.Key ?? string.Empty;
    }
}
