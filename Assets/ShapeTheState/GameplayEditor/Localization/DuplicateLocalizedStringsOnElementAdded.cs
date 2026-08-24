using System;
using System.Reflection;
using ArtificeToolkit.Editor;
using CleanLocalizedStringInspector;
using CleanLocalizedStringInspector.Editor;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace ShapeTheState.GameplayEditor.Localization;

#if CUSTOM_ARTIFICE
/// <summary>
/// When a new element is added to (or pasted onto) an array in an Artifice list, Unity clones the previous
/// element's data, so every <see cref="LocalizedString"/> in the clone keeps the previous element's table-entry
/// reference. Duplicate each one's text into a fresh table key so the new element is independently editable and
/// never rewrites the previous element's localization.
/// </summary>
[InitializeOnLoad]
internal static class DuplicateLocalizedStringsOnElementAdded
{
    static DuplicateLocalizedStringsOnElementAdded()
    {
        Artifice_VisualElement_AbstractListView.ElementAdded += OnElementAdded;
    }

    private static void OnElementAdded(SerializedProperty element)
    {
        if (element == null)
            return;

        var changed = false;
        var iterator = element.Copy();
        var end = iterator.GetEndProperty();

        while (iterator.Next(true) && !SerializedProperty.EqualContents(iterator, end))
        {
            if (iterator.type != nameof(LocalizedString))
                continue;

            if (iterator.boxedValue is not LocalizedString localizedString)
                continue;

            iterator.boxedValue = DuplicateIntoFreshKey(localizedString, iterator);
            changed = true;
        }

        if (changed)
            element.serializedObject.ApplyModifiedProperties();
    }

    private static LocalizedString DuplicateIntoFreshKey(LocalizedString source, SerializedProperty property)
    {
        if (source.IsEmpty || LocalizationSettings.HasSettings == false)
            return new LocalizedString();

        var collection = LocalizationEditorSettings.GetStringTableCollection(source.TableReference);
        if (collection == null)
            return new LocalizedString();

        var sourceTable = LocalizationSettings.StringDatabase.GetTable(source.TableReference);
        var sourceEntry = sourceTable?.GetEntryFromReference(source.TableEntryReference);
        if (sourceTable == null || sourceEntry == null)
            return new LocalizedString();

        // Create a fresh entry with the source text, then copy the text for every other locale in the collection.
        var newEntry = sourceTable.AddEntry($"TEMP_{Guid.NewGuid():N}", sourceEntry.Value);
        foreach (var table in collection.StringTables)
        {
            if (table == sourceTable)
                continue;
            table.AddEntry(newEntry.KeyId, table.GetEntry(sourceEntry.KeyId)?.Value ?? "");
        }

        // Name the key from the field's CleanLocalizedString template (falls back to the default template).
        var template = ResolveKeyNameTemplate(property)?.KeyNameTemplate ?? NameTemplateToken.DefaultTemplate;
        var keyName = LocalizationKeyNameGenerator.GetKeyNameFromTemplate(template, property, newEntry, sourceTable.SharedData);
        if (!string.IsNullOrEmpty(keyName))
            sourceTable.SharedData.RenameKey(newEntry.KeyId, keyName);

        foreach (var table in collection.StringTables)
            EditorUtility.SetDirty(table);
        EditorUtility.SetDirty(sourceTable.SharedData);
        AssetDatabase.SaveAssets();

        return new LocalizedString
        {
            TableReference = sourceTable.SharedData.TableCollectionNameGuid,
            TableEntryReference = newEntry.KeyId
        };
    }

    /// <summary> Returns the <see cref="CleanLocalizedStringAttribute"/> on the field behind the property, or null. </summary>
    private static CleanLocalizedStringAttribute ResolveKeyNameTemplate(SerializedProperty property)
    {
        Type type = property.serializedObject.targetObject.GetType();
        var segments = property.propertyPath.Split('.');
        var last = segments.Length - 1;

        for (var i = 0; i <= last; i++)
        {
            var segment = segments[i];
            if (segment == "Array" || segment == "data" || segment.StartsWith("data[") || segment.StartsWith("["))
                continue;

            var field = type?.GetField(segment, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null)
                return null;

            if (i == last)
                return field.GetCustomAttribute<CleanLocalizedStringAttribute>();

            type = field.FieldType;
            if (type != null && type.IsGenericType && type.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>))
                type = type.GetGenericArguments()[0];
        }

        return null;
    }
}
#endif
