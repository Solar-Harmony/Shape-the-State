using ArtificeToolkit.Attributes;

namespace ShapeTheState.Gameplay.Dialogue.Localization;

/// <summary>
/// Validates a <see cref="UnityEngine.Localization.LocalizedString"/> field: it must have a
/// key assigned, the key must exist in the expected string table collection, and the source
/// (English) entry must contain non-empty text. Surfaced through the Artifice validator, both
/// inline in the inspector and in the Artifice Validator window.
/// </summary>
public class ValidLocalizedStringAttribute : ValidatorAttribute
{
    /// <summary>Collection the reference must point to. Empty allows any collection.</summary>
    public string ExpectedCollection;

    public ValidLocalizedStringAttribute(string expectedCollection = "")
    {
        ExpectedCollection = expectedCollection;
    }
}
