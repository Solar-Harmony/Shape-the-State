using ArtificeToolkit.Editor.Artifice_CustomAttributeDrawers;
using ArtificeToolkit.Editor.Artifice_CustomAttributeDrawers.CustomAttributeDrawer_Validators;
using ArtificeToolkit.Editor.Resources;
using ShapeTheState.Gameplay.Dialogue.Localization;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.GameplayEditor.Localization;

/// <summary>
/// Inline inspector InfoBox for <see cref="LocalizedTableAttribute"/> fields. Delegates to the
/// same <see cref="LocalizedStringValidationHelper.Validate"/> used by the project-wide
/// <see cref="Artifice_ValidatorModule_LocalizedStrings"/>, so inline and window results match.
/// The attribute is a non-validator CustomAttribute, so only this drawer reports it inline while
/// the module owns window reporting (no double-reporting from the built-in checker).
/// </summary>
[Artifice_CustomAttributeDrawer(typeof(LocalizedTableAttribute))]
public class Artifice_CustomAttributeDrawer_LocalizedTable : Artifice_CustomAttributeDrawer_LocalizedValidatorBase
{
    public override string LogMessage => _logMessage;
    public override Sprite LogSprite => Artifice_SCR_CommonResourcesHolder.instance.ErrorIcon;
    public override LogType LogType => LogType.Error;

    private string _logMessage = "";

    protected override bool IsApplicableToProperty(SerializedProperty property) =>
        property.propertyType == SerializedPropertyType.Generic;

    public override bool IsValid(SerializedProperty property)
    {
        var localized = LocalizedStringValidationHelper.Resolve(property);
        var requiredCollection = (Attribute as LocalizedTableAttribute)?.Collection;

        var result = LocalizedStringValidationHelper.Validate(localized, requiredCollection);
        if (!result.IsValid)
        {
            _logMessage = result.Message;
            return false;
        }

        return true;
    }
}
