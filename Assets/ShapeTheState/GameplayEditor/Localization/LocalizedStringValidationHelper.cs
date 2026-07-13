using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using ArtificeToolkit.Editor;

namespace ShapeTheState.GameplayEditor.Localization;

/// <summary>
/// Shared logic for validating <see cref="LocalizedString"/> fields: resolves the actual
/// instance behind a <see cref="SerializedProperty"/>, looks up its source (English) text in
/// the referenced string table collection, and produces a validation result. Used by both the
/// project-wide validator module and the inline Artifice drawers.
/// </summary>
internal static class LocalizedStringValidationHelper
{
    private const string SourceLocaleCode = "en";

    public readonly struct Result
    {
        public readonly bool IsValid;
        public readonly string Message;

        private Result(bool isValid, string message)
        {
            IsValid = isValid;
            Message = message;
        }

        public static readonly Result Valid = new(true, "");
        public static Result Invalid(string message) => new(false, message);
    }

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

    /// <summary>
    /// Core validation: the reference must have an entry assigned, optionally belong to
    /// <paramref name="requiredCollection"/>, exist in the shared table, and have non-empty
    /// English source text.
    /// </summary>
    public static Result Validate(LocalizedString localized, string requiredCollection = null)
    {
        if (localized == null || localized.IsEmpty)
            return Result.Invalid("Localized string has no entry assigned.");

        var collectionName = localized.TableReference.TableCollectionName;

        if (!string.IsNullOrEmpty(requiredCollection) && collectionName != requiredCollection)
            return Result.Invalid($"Points to collection '{collectionName}', expected '{requiredCollection}'.");

        if (string.IsNullOrEmpty(collectionName))
            return Result.Invalid("Localized string has no table collection assigned.");

        var collection = LocalizationEditorSettings.GetStringTableCollection(collectionName);
        if (collection == null)
            return Result.Invalid($"String table collection '{collectionName}' does not exist.");

        var entry = collection.SharedData.GetEntryFromReference(localized.TableEntryReference);
        if (entry == null)
            return Result.Invalid("Referenced key does not exist in the string table.");

        var sourceTable = collection.StringTables
            .FirstOrDefault(t => t.LocaleIdentifier.Code == SourceLocaleCode);
        var source = sourceTable?.GetEntry(entry.Id)?.Value;
        if (string.IsNullOrWhiteSpace(source))
            return Result.Invalid("Referenced entry has empty source (English) text.");

        return Result.Valid;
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

        var entry = collection.SharedData.GetEntryFromReference(localized.TableEntryReference);
        if (entry == null)
            return null;

        var sourceTable = collection.StringTables
            .FirstOrDefault(t => t.LocaleIdentifier.Code == SourceLocaleCode);
        return sourceTable?.GetEntry(entry.Id)?.Value;
    }
}
