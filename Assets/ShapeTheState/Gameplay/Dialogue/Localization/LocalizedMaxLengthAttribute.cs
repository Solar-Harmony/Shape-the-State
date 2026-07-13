using ArtificeToolkit.Attributes;

namespace ShapeTheState.Gameplay.Dialogue.Localization;

/// <summary>
/// Validates that the source (English) text of a
/// <see cref="UnityEngine.Localization.LocalizedString"/> field does not exceed a maximum
/// character count. Useful for space-constrained UI such as dialogue choice buttons.
/// Surfaced through the Artifice validator.
/// </summary>
public class LocalizedMaxLengthAttribute : ValidatorAttribute
{
    public int Length;

    public LocalizedMaxLengthAttribute(int length)
    {
        Length = length;
    }
}
