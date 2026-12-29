using ArtificeToolkit.Attributes;

namespace SolarHarmony.ArtificeToolkitExtensions
{
    public class HorizontalLineAttribute(float spacing) : CustomAttribute, IArtifice_ArrayAppliedAttribute
    {
        public readonly float Spacing = spacing;

        public HorizontalLineAttribute() : this(6f)
        {
        }
    }
}
