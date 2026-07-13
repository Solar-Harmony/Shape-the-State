using ArtificeToolkit.Editor.Artifice_CustomAttributeDrawers;
using ArtificeToolkit.Editor.Artifice_CustomAttributeDrawers.CustomAttributeDrawer_Validators;
using ArtificeToolkit.Editor.Resources;
using ShapeTheState.Gameplay.Dialogue.Localization;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.GameplayEditor.Localization;

[Artifice_CustomAttributeDrawer(typeof(LocalizedMaxLengthAttribute))]
public class Artifice_CustomAttributeDrawer_LocalizedMaxLength : Artifice_CustomAttributeDrawer_LocalizedValidatorBase
{
    public override string LogMessage => _logMessage;
    public override Sprite LogSprite => Artifice_SCR_CommonResourcesHolder.instance.ErrorIcon;
    public override LogType LogType => LogType.Error;

    private string _logMessage = "";

    protected override bool IsApplicableToProperty(SerializedProperty property) =>
        property.propertyType == SerializedPropertyType.Generic;

    public override bool IsValid(SerializedProperty property)
    {
        var max = (Attribute as LocalizedMaxLengthAttribute)?.Length ?? 0;
        if (max <= 0)
            return true;

        var localized = LocalizedStringValidationHelper.Resolve(property);
        var source = LocalizedStringValidationHelper.GetSourceValue(localized);

        // Missing/empty source is the project-wide LocalizedString module's concern, not ours.
        if (string.IsNullOrEmpty(source))
            return true;

        if (source.Length > max)
        {
            _logMessage = $"Source text is {source.Length} characters, exceeds limit of {max}.";
            return false;
        }

        return true;
    }
}
