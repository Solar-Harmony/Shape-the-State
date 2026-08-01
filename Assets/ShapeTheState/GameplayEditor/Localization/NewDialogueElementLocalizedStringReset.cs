using ArtificeToolkit.Editor;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEditor;
using UnityEngine.Localization;

namespace ShapeTheState.GameplayEditor.Localization;

/// <summary>
/// When a new element is added to a <see cref="DialogueLine"/> or <see cref="DialoguePromptCandidate"/> list,
/// Unity clones the previous element, so its <see cref="LocalizedString"/> keeps the previous element's table
/// entry reference. Editing the new element's text would then rewrite the previous element's text as well.
/// Clear the reference on the newly added element so the CleanLocalizedString drawer generates a fresh key
/// on the first edit.
/// </summary>
[InitializeOnLoad]
internal static class NewDialogueElementLocalizedStringReset
{
    static NewDialogueElementLocalizedStringReset()
    {
        Artifice_VisualElement_AbstractListView.ElementAdded += OnElementAdded;
    }

    private static void OnElementAdded(SerializedProperty element)
    {
        if (IsResettableElement(element) == false)
            return;

        var prompt = element.FindPropertyRelative(nameof(DialogueLine.Prompt));
        if (prompt == null)
            return;

        if (prompt.boxedValue is not LocalizedString localizedString || localizedString.IsEmpty)
            return;

        prompt.boxedValue = new LocalizedString();
        prompt.serializedObject.ApplyModifiedProperties();
    }

    private static bool IsResettableElement(SerializedProperty element)
    {
        if (element.propertyType == SerializedPropertyType.ManagedReference)
            return element.managedReferenceValue is DialogueLine;

        return element.type == nameof(DialogueLine) ||
               element.type == nameof(DialoguePromptCandidate);
    }
}
