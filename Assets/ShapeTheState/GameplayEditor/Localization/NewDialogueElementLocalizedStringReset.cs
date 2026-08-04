using ArtificeToolkit.Editor;
using UnityEditor;
using UnityEngine.Localization;

namespace ShapeTheState.GameplayEditor.Localization;

/// <summary>
/// When a new element is added to (or pasted onto) an array in an Artifice list, Unity clones the previous
/// element's data, so every <see cref="LocalizedString"/> in the clone keeps the previous element's table-entry
/// reference. Editing the new element's text would then rewrite the previous element's text as well.
/// Walk the newly added/pasted element's serialized subtree and unlink every <see cref="LocalizedString"/> so
/// the CleanLocalizedString drawer generates a fresh key on the first edit.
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
        if (element == null)
            return;

        var changed = false;
        var iterator = element.Copy();
        var end = iterator.GetEndProperty();

        while (iterator.Next(true) && !SerializedProperty.EqualContents(iterator, end))
        {
            if (iterator.type != nameof(LocalizedString))
                continue;

            if (iterator.boxedValue is not LocalizedString localizedString || localizedString.IsEmpty)
                continue;

            iterator.boxedValue = new LocalizedString();
            changed = true;
        }

        if (changed)
            element.serializedObject.ApplyModifiedProperties();
    }
}
