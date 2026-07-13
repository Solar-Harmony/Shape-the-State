using ArtificeToolkit.Editor.Artifice_CustomAttributeDrawers.CustomAttributeDrawer_Validators;
using UnityEditor;
using UnityEngine.UIElements;

namespace ShapeTheState.GameplayEditor.Localization;

/// <summary>
/// Base for LocalizedString-related inline validator drawers. The default Artifice validator
/// only re-runs when the tracked property value changes, but LocalizedString validity also
/// depends on external string-table data (entries/text edited elsewhere). This base polls the
/// InfoBox on the UI scheduler so the inline result stays in sync — mirroring the auto-refresh
/// of the Artifice Validator window.
/// </summary>
public abstract class Artifice_CustomAttributeDrawer_LocalizedValidatorBase : Artifice_CustomAttributeDrawer_Validator_BASE
{
    private const long PollIntervalMs = 500;

    public override VisualElement OnPrePropertyGUI(SerializedProperty property)
    {
        var element = base.OnPrePropertyGUI(property);

        // Re-evaluate periodically to catch changes in the string table that the property-value
        // tracker cannot observe.
        InfoBox?.schedule.Execute(() =>
        {
            if (property.serializedObject.targetObject == null)
                return;
            OnPropertyValueChanged(property);
        }).Every(PollIntervalMs);

        return element;
    }
}
