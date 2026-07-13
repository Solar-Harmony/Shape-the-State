using System;
using ArtificeToolkit.Attributes;

namespace ShapeTheState.Gameplay.Dialogue.Localization;

/// <summary>
/// Marks a <see cref="UnityEngine.Localization.LocalizedString"/> field as required to
/// reference a specific string table collection. This is a plain marker (not a
/// <see cref="ValidatorAttribute"/>): the project-wide LocalizedString validator module owns
/// window reporting and reads this to enforce the collection, while a lightweight drawer shows
/// the same result inline in the inspector. Being a non-validator CustomAttribute keeps the
/// built-in checker from double-reporting it.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public class LocalizedTableAttribute : CustomAttribute
{
    /// <summary>Collection the reference must point to.</summary>
    public string Collection;

    public LocalizedTableAttribute(string collection)
    {
        Collection = collection;
    }
}
