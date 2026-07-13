using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using ArtificeToolkit.Editor;

namespace ShapeTheState.GameplayEditor.Localization;

/// <summary>
/// Shared helpers for the LocalizedString Artifice validator drawers: resolves the actual
/// <see cref="LocalizedString"/> behind a <see cref="SerializedProperty"/> and looks up its
/// source (English) text in the referenced string table collection.
/// </summary>
internal static class LocalizedStringValidationHelper
{
    private const string SourceLocaleCode = "en";

    /// <summary>Resolves the <see cref="LocalizedString"/> instance behind the property, or null.</summary>
    public static LocalizedString Resolve(SerializedProperty property)
    {
        try
        {
            var (parent, member) = Artifice_SerializedPropertyExtensions
                .ResolveNestedMember(property.propertyPath, property.serializedObject.targetObject);

            if (member is System.Reflection.FieldInfo field && parent != null)
                return field.GetValue(parent) as LocalizedString;
        }
        catch
        {
            // Unresolvable path (e.g. transient nested state during a scan); treat as no value.
        }

        return null;
    }

    public static bool HasKey(LocalizedString localized) =>
        localized is { IsEmpty: false };

    public static string CollectionName(LocalizedString localized)
    {
        if (localized == null || localized.IsEmpty)
            return string.Empty;
        return localized.TableReference.TableCollectionName ?? string.Empty;
    }

    /// <summary>
    /// Returns the English source string for the reference, or null when the collection,
    /// key, or entry cannot be resolved.
    /// </summary>
    public static string GetSourceValue(LocalizedString localized)
    {
        if (localized == null || localized.IsEmpty)
            return null;

        var collectionName = localized.TableReference.TableCollectionName;
        if (string.IsNullOrEmpty(collectionName))
            return null;

        var collection = LocalizationEditorSettings.GetStringTableCollection(collectionName);
        if (collection == null)
            return null;

        var shared = collection.SharedData;
        var entry = shared.GetEntryFromReference(localized.TableEntryReference);
        if (entry == null)
            return null;

        var sourceTable = collection.StringTables
            .FirstOrDefault(t => t.LocaleIdentifier.Code == SourceLocaleCode);
        if (sourceTable == null)
            return null;

        return sourceTable.GetEntry(entry.Id)?.Value;
    }

    /// <summary>True when the key exists in the collection's shared table data.</summary>
    public static bool KeyExists(LocalizedString localized)
    {
        if (localized == null || localized.IsEmpty)
            return false;

        var collectionName = localized.TableReference.TableCollectionName;
        if (string.IsNullOrEmpty(collectionName))
            return false;

        var collection = LocalizationEditorSettings.GetStringTableCollection(collectionName);
        return collection != null &&
               collection.SharedData.GetEntryFromReference(localized.TableEntryReference) != null;
    }
}
