using ArtificeToolkit.Editor.Artifice_CustomAttributeDrawers;
using ArtificeToolkit.Editor.Artifice_CustomAttributeDrawers.CustomAttributeDrawer_Validators;
using ArtificeToolkit.Editor.Resources;
using ShapeTheState.Gameplay.Dialogue.Localization;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.GameplayEditor.Localization;

[Artifice_CustomAttributeDrawer(typeof(ValidLocalizedStringAttribute))]
public class Artifice_CustomAttributeDrawer_ValidLocalizedString : Artifice_CustomAttributeDrawer_Validator_BASE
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

        if (!LocalizedStringValidationHelper.HasKey(localized))
        {
            _logMessage = "Localized string has no entry assigned.";
            return false;
        }

        var expected = (Attribute as ValidLocalizedStringAttribute)?.ExpectedCollection ?? "";
        if (!string.IsNullOrEmpty(expected))
        {
            var actual = LocalizedStringValidationHelper.CollectionName(localized);
            if (actual != expected)
            {
                _logMessage = $"Points to collection '{actual}', expected '{expected}'.";
                return false;
            }
        }

        if (!LocalizedStringValidationHelper.KeyExists(localized))
        {
            _logMessage = "Referenced key does not exist in the string table.";
            return false;
        }

        var source = LocalizedStringValidationHelper.GetSourceValue(localized);
        if (string.IsNullOrWhiteSpace(source))
        {
            _logMessage = "Referenced entry has empty source (English) text.";
            return false;
        }

        return true;
    }
}
