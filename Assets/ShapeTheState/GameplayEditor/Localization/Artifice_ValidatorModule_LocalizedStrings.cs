using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ArtificeToolkit.Editor;
using ArtificeToolkit.Editor.Resources;
using ShapeTheState.Gameplay.Dialogue.Localization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.GameplayEditor.Localization;

/// <summary>
/// Artifice validator module that systematically validates every <see cref="LocalizedString"/>
/// field on every ScriptableObject in the project — no per-field attribute required. Each
/// reference must have an entry assigned that exists in its collection and has non-empty
/// English source text. When a field is additionally decorated with
/// <see cref="LocalizedTableAttribute"/>, the referenced collection is enforced too.
/// </summary>
public class Artifice_ValidatorModule_LocalizedStrings : Artifice_ValidatorModule
{
    public override string DisplayName { get; protected set; } = "[ScriptableObject] LocalizedString Checker";

    private static readonly Sprite ErrorIcon = Artifice_SCR_CommonResourcesHolder.instance.ErrorIcon;

    public override IEnumerator ValidateCoroutine(List<GameObject> _)
    {
        var scriptableObjects = Artifice_ValidatorExtensions.FindScriptableObjects(ModuleConfiguration.assetPathsToInclude);
        var queue = Artifice_ValidatorModule_ScriptableObject_CustomAttributeChecker.GetSerializedPropertyQueue(scriptableObjects);

        var visited = new HashSet<SerializedProperty>();

        while (queue.Count > 0)
        {
            var property = queue.Dequeue();

            if (property.serializedObject.targetObject == null ||
                Artifice_ValidatorExtensions.ShouldValidateProperty(property) == false)
                continue;

            if (!visited.Add(property))
                continue;

            foreach (var child in property.GetVisibleChildren())
                queue.Enqueue(child);

            ValidateProperty(property);

            yield return null;
        }
    }

    private void ValidateProperty(SerializedProperty property)
    {
        // LocalizedString serializes as a Generic property.
        if (property.propertyType != SerializedPropertyType.Generic)
            return;

        var (localized, fieldInfo) = ResolveLocalizedString(property);
        if (localized == null && fieldInfo == null)
            return; // Not a LocalizedString field.

        // The [LocalizedTable] marker (if present) enforces a specific collection; every
        // localized string is validated for a missing/empty entry regardless.
        var requiredCollection = fieldInfo?.GetCustomAttribute<LocalizedTableAttribute>()?.Collection;
        var result = LocalizedStringValidationHelper.Validate(localized, requiredCollection);
        if (result.IsValid)
            return;

        var target = property.serializedObject.targetObject;
        var assetPath = AssetDatabase.GetAssetPath(target);

        Logs.Add(new Artifice_Validator.ValidatorLog(
            ErrorIcon,
            $"[{property.displayName}] {result.Message}",
            LogType.Error,
            GetType(),
            target,
            string.IsNullOrEmpty(assetPath) ? "" : assetPath
        ));
    }

    /// <summary>
    /// Resolves the property to its <see cref="LocalizedString"/> value and declaring field.
    /// Returns (null, null) when the property is not a LocalizedString field.
    /// </summary>
    private static (LocalizedString, FieldInfo) ResolveLocalizedString(SerializedProperty property)
    {
        try
        {
            var (parent, member) = Artifice_SerializedPropertyExtensions
                .ResolveNestedMember(property.propertyPath, property.serializedObject.targetObject);

            if (member is FieldInfo field && typeof(LocalizedString).IsAssignableFrom(field.FieldType))
                return (field.GetValue(parent) as LocalizedString, field);
        }
        catch
        {
            // Unresolvable path during scan; ignore.
        }

        return (null, null);
    }
}
