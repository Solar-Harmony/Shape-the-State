using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace ShapeTheState.GameplayEditor.Localization;

/// <summary>
/// One-shot migration tool. Takes the original designer-authored English text stored
/// in the <c>*_Old</c> fields of the dialogue data model and rebuilds the "Dialogues"
/// string table with stable ID-style keys plus the English source strings.
///
/// The French locale is intentionally left empty (untranslated). The tool wipes the
/// existing collection first so no stale keys survive, then walks every
/// <see cref="DialogueSequenceSO"/> depth-first — lines, special prompts, choices and
/// follow-up lines — and every referenced <see cref="SpeakerSO"/>, assigning a
/// <see cref="LocalizedString"/> to each prompt. Validation is handled separately by the
/// Artifice validator attributes on the prompt fields.
/// </summary>
public static class ExportOldDialogueToTable
{
    private const string TableCollectionName = "Dialogues";
    private const string SourceLocaleCode = "en";
    private const string UntranslatedLocaleCode = "fr";

    [MenuItem("Shape the State/Localization/Export Old Dialogue to Table")]
    public static void Export()
    {
        var collection = LocalizationEditorSettings.GetStringTableCollection(TableCollectionName);
        if (collection == null)
        {
            EditorUtility.DisplayDialog(
                "Export Failed",
                $"No String Table Collection named '{TableCollectionName}' was found.",
                "OK");
            return;
        }

        var sequenceGuids = AssetDatabase.FindAssets("t:DialogueSequenceSO");
        if (sequenceGuids.Length == 0)
        {
            EditorUtility.DisplayDialog("Export Failed", "No DialogueSequenceSO assets found.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog(
                "Export Old Dialogue",
                $"This will WIPE the '{TableCollectionName}' string table and rebuild it from the " +
                "original _Old text on every dialogue asset.\n\n" +
                "English will be filled from the source text; French will be left empty.\n\n" +
                "This cannot be undone via Ctrl+Z on the table assets. Continue?",
                "Wipe & Export", "Cancel"))
        {
            return;
        }

        var sharedData = collection.SharedData;
        var sourceTable = GetTable(collection, SourceLocaleCode);
        if (sourceTable == null)
        {
            EditorUtility.DisplayDialog(
                "Export Failed",
                $"No '{SourceLocaleCode}' locale table exists in the '{TableCollectionName}' collection.",
                "OK");
            return;
        }

        var context = new ExportContext(collection, sharedData, sourceTable);

        try
        {
            // 1. Wipe every locale table and all shared keys so nothing stale remains.
            foreach (var table in collection.StringTables)
            {
                table.Clear();
                EditorUtility.SetDirty(table);
            }
            sharedData.Clear();
            EditorUtility.SetDirty(sharedData);

            // 2. Export every sequence, collecting referenced speakers along the way.
            var sequences = sequenceGuids
                .Select(guid => AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(seq => seq != null)
                .OrderBy(seq => seq.name)
                .ToList();

            for (int s = 0; s < sequences.Count; s++)
            {
                var sequence = sequences[s];

                if (EditorUtility.DisplayCancelableProgressBar(
                        "Exporting Dialogue",
                        $"{sequence.name} ({s + 1}/{sequences.Count})",
                        (float)(s + 1) / sequences.Count))
                {
                    Debug.LogWarning("[Export] Cancelled by user. Table is in a partial state.");
                    return;
                }

                Undo.RecordObject(sequence, "Export Old Dialogue");
                ProcessLines(sequence.Lines, SanitizeKey(sequence.name), "", context);
                EditorUtility.SetDirty(sequence);
                context.SequencesProcessed++;

                if (sequence.SpeakerSO != null)
                    context.Speakers.Add(sequence.SpeakerSO);
            }

            // 3. Export speaker display names.
            foreach (var speaker in context.Speakers)
            {
                string key = $"SPEAKER_{SanitizeKey(speaker.name)}";
                EnsureEntry(key, speaker.name, context);

                Undo.RecordObject(speaker, "Export Old Dialogue");
                speaker.Name = new LocalizedString(TableCollectionName, key);
                EditorUtility.SetDirty(speaker);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Debug.Log($"[Export] Done. {context.SequencesProcessed} sequences, {context.EntryCount} entries, " +
                  $"{context.Speakers.Count} speakers. {context.EmptySourceWarnings} empty source strings.");

        ShowExportSummary(context);
    }

    // ── Traversal ─────────────────────────────────────────────────────

    private static void ProcessLines(List<DialogueLine> lines, string seqName, string parentPath, ExportContext ctx)
    {
        if (lines == null) return;

        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line == null) continue;

            string lineKey = $"{seqName}_{parentPath}{i}";
            AssignPrompt(line, lineKey, ctx);

            for (int sp = 0; sp < line.SpecialPrompts.Count; sp++)
            {
                var special = line.SpecialPrompts[sp];
                if (special == null) continue;

                AssignPrompt(special, $"{lineKey}_SPECIAL_{sp}", ctx);
            }

            ProcessChoices(line.Choices, lineKey, seqName, ctx);
        }
    }

    private static void ProcessChoices(List<DialogueChoice> choices, string lineKey, string seqName, ExportContext ctx)
    {
        if (choices == null) return;

        for (int c = 0; c < choices.Count; c++)
        {
            var choice = choices[c];
            if (choice == null) continue;

            string choiceKey = $"{lineKey}_CHOICE_{c}";
            AssignPrompt(choice, choiceKey, ctx);

            if (choice.FollowUpLines is { Count: > 0 })
                ProcessLines(choice.FollowUpLines, seqName, $"{choiceKey}_FOLLOWUP_", ctx);
        }
    }

    // ── Entry creation ────────────────────────────────────────────────

    private static void AssignPrompt(object promptOwner, string key, ExportContext ctx)
    {
        string oldText = promptOwner switch
        {
            DialogueLine dl => dl.Prompt_Old,
            DialogueChoice dc => dc.Prompt_Old,
            DialoguePromptCandidate dp => dp.Prompt_Old,
            _ => null
        };

        if (string.IsNullOrEmpty(oldText))
        {
            ctx.EmptySourceWarnings++;
            Debug.LogWarning($"[Export] '{key}' has empty _Old text; entry will be created but blank.");
        }

        EnsureEntry(key, oldText ?? string.Empty, ctx);

        var localized = new LocalizedString(TableCollectionName, key);
        switch (promptOwner)
        {
            case DialogueLine dl: dl.Prompt = localized; break;
            case DialogueChoice dc: dc.Prompt = localized; break;
            case DialoguePromptCandidate dp: dp.Prompt = localized; break;
        }
    }

    /// <summary>
    /// Adds the key to the shared data and the English source string. French is left empty.
    /// Guards against duplicate keys produced by identically-named sequences.
    /// </summary>
    private static void EnsureEntry(string key, string englishValue, ExportContext ctx)
    {
        if (ctx.SharedData.Contains(key))
        {
            Debug.LogWarning($"[Export] Duplicate key '{key}' skipped (likely two sequences share a name).");
            return;
        }

        ctx.SharedData.AddKey(key);
        ctx.SourceTable.AddEntry(key, englishValue);
        // French intentionally left with no entry — untranslated.

        ctx.EntryCount++;
    }

    // ── Helpers ───────────────────────────────────────────────────────

    private static StringTable GetTable(StringTableCollection collection, string localeCode) =>
        collection.StringTables.FirstOrDefault(t => t.LocaleIdentifier.Code == localeCode);

    private static string SanitizeKey(string name)
    {
        if (string.IsNullOrEmpty(name))
            return "UNNAMED";

        var sanitized = Regex.Replace(name.ToUpperInvariant(), @"[^A-Z0-9]", "_");
        sanitized = Regex.Replace(sanitized, @"_+", "_").Trim('_');
        return string.IsNullOrEmpty(sanitized) ? "UNNAMED" : sanitized;
    }

    private static void ShowExportSummary(ExportContext ctx)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Sequences: {ctx.SequencesProcessed}");
        sb.AppendLine($"Entries created: {ctx.EntryCount}");
        sb.AppendLine($"Speakers: {ctx.Speakers.Count}");
        if (ctx.EmptySourceWarnings > 0)
            sb.AppendLine($"Empty source strings: {ctx.EmptySourceWarnings}");
        sb.AppendLine();
        sb.Append("Run the Artifice Validator to verify every prompt resolves to a filled key.");

        EditorUtility.DisplayDialog("Export Complete", sb.ToString(), "OK");
    }

    // ── State ─────────────────────────────────────────────────────────

    private class ExportContext
    {
        public readonly StringTableCollection Collection;
        public readonly SharedTableData SharedData;
        public readonly StringTable SourceTable;
        public readonly HashSet<SpeakerSO> Speakers = new();

        public int SequencesProcessed;
        public int EntryCount;
        public int EmptySourceWarnings;

        public ExportContext(StringTableCollection collection, SharedTableData sharedData, StringTable sourceTable)
        {
            Collection = collection;
            SharedData = sharedData;
            SourceTable = sourceTable;
        }
    }
}
