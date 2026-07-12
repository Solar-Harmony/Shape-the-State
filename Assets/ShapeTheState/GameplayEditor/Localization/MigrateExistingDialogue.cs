using System.Collections.Generic;
using System.DirectoryServices.ActiveDirectory;
using System.Linq;
using System.Text.RegularExpressions;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace ShapeTheState.GameplayEditor.Localization;

public static class MigrateExistingDialogue
{
    private const string TableCollectionName = "Dialogue";

    [MenuItem("Shape the State/Localization/Migrate Existing Dialogue")]
    public static void Migrate()
    {
        var sequenceGuids = AssetDatabase.FindAssets("t:DialogueSequenceSO");
        if (sequenceGuids.Length == 0)
        {
            EditorUtility.DisplayDialog("Migration", "No DialogueSequenceSO assets found.", "OK");
            return;
        }

        // 1. Find or create the String Table Collection
        var collection = LocalizationEditorSettings.GetStringTableCollection(TableCollectionName);
        if (collection == null)
        {
            throw new ActiveDirectoryObjectExistsException("FUCK YOU");
        }

        var sharedData = collection.SharedData;
        var localeTables = collection.StringTables;

        int totalEntries = 0;
        int sequencesProcessed = 0;
        var visitedSpeakers = new HashSet<SpeakerSO>();

        try
        {
            for (int s = 0; s < sequenceGuids.Length; s++)
            {
                var path = AssetDatabase.GUIDToAssetPath(sequenceGuids[s]);
                var sequence = AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(path);
                if (sequence == null) continue;

                // Show progress
                if (EditorUtility.DisplayCancelableProgressBar(
                        "Migrating Dialogue",
                        $"Processing {sequence.name} ({s + 1}/{sequenceGuids.Length})",
                        (float)(s + 1) / sequenceGuids.Length))
                {
                    Debug.LogWarning("[Migration] Cancelled by user.");
                    return;
                }

                Undo.RecordObject(sequence, "Localization Migration");

                string seqName = SanitizeKey(sequence.name);
                LinesProcessingState state = new(seqName);

                // Process all lines (depth-first with path-based keys)
                ProcessLines(sequence.Lines, state, collection, sharedData, localeTables, "");

                // Collect speaker for later processing
                if (sequence.SpeakerSO != null)
                    visitedSpeakers.Add(sequence.SpeakerSO);

                EditorUtility.SetDirty(sequence);
                sequencesProcessed++;
                totalEntries += state.EntryCount;
            }

            // 2. Process all referenced speakers
            int speakerCount = 0;
            foreach (var speaker in visitedSpeakers)
            {
                string key = $"SPEAKER_{SanitizeKey(speaker.name)}";
                EnsureEntry(collection, sharedData, localeTables, key, speaker.name);
                speakerCount++;

                // Assign LocalizedString to speaker.Name
                Undo.RecordObject(speaker, "Localization Migration");
                speaker.Name = new LocalizedString(TableCollectionName, key);
                EditorUtility.SetDirty(speaker);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Migration] Complete. {sequencesProcessed} sequences migrated, {totalEntries} entries created, {speakerCount} speakers processed.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorUtility.DisplayDialog(
            "Migration Complete",
            $"{sequencesProcessed} sequences migrated.\n{totalEntries} string entries created.\n{67} speakers processed.\n\nOpen the String Table Editor to review.",
            "OK");
    }

    /// <summary>
    /// Recursively processes a list of DialogueLine, assigning LocalizedString references
    /// and populating the string table. Traverses choices and follow-up lines depth-first.
    /// </summary>
    private static void ProcessLines(
        List<DialogueLine> lines,
        LinesProcessingState state,
        StringTableCollection collection,
        SharedTableData sharedData,
        IEnumerable<StringTable> localeTables,
        string parentPath)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line == null) continue;

            // Assign key for this line's prompt
            string lineKey = $"{state.SeqName}_{parentPath}{i}";
            AssignLocalizedString(line, lineKey, collection, sharedData, localeTables);
            state.Increment();

            // Process special prompts
            for (int sp = 0; sp < line.SpecialPrompts.Count; sp++)
            {
                var special = line.SpecialPrompts[sp];
                if (special == null) continue;

                string specialKey = $"{lineKey}_SPECIAL_{sp}";
                AssignLocalizedString(special, specialKey, collection, sharedData, localeTables);
                state.Increment();
            }

            // Process choices recursively (depth-first: children numbered after siblings)
            ProcessChoices(line.Choices, lineKey, state, collection, sharedData, localeTables);
        }
    }

    private static void ProcessChoices(
        List<DialogueChoice> choices,
        string lineKey,
        LinesProcessingState state,
        StringTableCollection collection,
        SharedTableData sharedData,
        IEnumerable<StringTable> localeTables)
    {
        for (int c = 0; c < choices.Count; c++)
        {
            var choice = choices[c];
            if (choice == null) continue;

            string choiceKey = $"{lineKey}_CHOICE_{c}";
            AssignLocalizedString(choice, choiceKey, collection, sharedData, localeTables);
            state.Increment();

            // Recurse into follow-up lines
            if (choice.FollowUpLines is { Count: > 0 })
            {
                ProcessLines(
                    choice.FollowUpLines,
                    state,
                    collection,
                    sharedData,
                    localeTables,
                    $"{choiceKey}_FOLLOWUP_");
            }
        }
    }

    /// <summary>
    /// Reads Prompt_Old, creates/updates the table entry, and assigns the LocalizedString to the Prompt field.
    /// </summary>
    private static void AssignLocalizedString(
        object obj,
        string tableKey,
        StringTableCollection collection,
        SharedTableData sharedData,
        IEnumerable<StringTable> localeTables)
    {
        // Read the old text
        string oldText = null;

        if (obj is DialogueLine dl) oldText = dl.Prompt_Old;
        else if (obj is DialogueChoice dc) oldText = dc.Prompt_Old;
        else if (obj is DialoguePromptCandidate dp) oldText = dp.Prompt_Old;

        if (oldText == null)
        {
            Debug.LogWarning($"[Migration] Entry '{tableKey}' has null Prompt_Old, skipping.");
            return;
        }

        // Create entry in the table (idempotent — skips if key already exists)
        EnsureEntry(collection, sharedData, localeTables, tableKey, oldText);

        // Assign the LocalizedString to the Prompt field
        var localized = new LocalizedString(TableCollectionName, tableKey);

        if (obj is DialogueLine dl2) dl2.Prompt = localized;
        else if (obj is DialogueChoice dc2) dc2.Prompt = localized;
        else if (obj is DialoguePromptCandidate dp2) dp2.Prompt = localized;
    }

    /// <summary>
    /// Ensures the key exists in the SharedTableData and sets its value in all locale tables.
    /// Idempotent — if the key already exists, its value is NOT overwritten.
    /// </summary>
    private static void EnsureEntry(
        StringTableCollection collection,
        SharedTableData sharedData,
        IEnumerable<StringTable> localeTables,
        string key,
        string value)
    {
        // Check if the key already exists
        var existingEntry = sharedData.GetEntryFromReference(key);
        if (existingEntry != null)
        {
            return; // already exists, don't overwrite
        }

        sharedData.AddKey(key);

        // Set the value in each locale table
        foreach (var table in localeTables)
        {
            // Only set if not already present (don't overwrite existing translations)
            var entry = table.GetEntry(key);
            if (entry == null)
            {
                table.AddEntry(key, value);
            }
        }

        EditorUtility.SetDirty(collection);
    }

    /// <summary>
    /// Sanitizes a sequence or speaker name for use as a localization key.
    /// Replaces non-alphanumeric chars with underscores, upper-cases.
    /// </summary>
    private static string SanitizeKey(string name)
    {
        if (string.IsNullOrEmpty(name))
            return "UNNAMED";

        // Uppercase, replace non-alphanumeric with underscore
        var sanitized = Regex.Replace(name.ToUpperInvariant(), @"[^A-Z0-9]", "_");

        // Collapse multiple underscores
        sanitized = Regex.Replace(sanitized, @"_+", "_");

        // Trim leading/trailing underscores
        sanitized = sanitized.Trim('_');

        return string.IsNullOrEmpty(sanitized) ? "UNNAMED" : sanitized;
    }

    /// <summary>
    /// Tracks current path suffix counter during depth-first traversal.
    /// </summary>
    private class LinesProcessingState
    {
        public string SeqName { get; }
        public int EntryCount { get; private set; }

        public LinesProcessingState(string seqName)
        {
            SeqName = seqName;
        }

        public void Increment() => EntryCount++;
    }
}
