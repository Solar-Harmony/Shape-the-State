using ArtificeToolkit.Attributes;

namespace SolarHarmony.ArtificeToolkitExtensions
{
    public class MaxLengthAttribute : ValidatorAttribute
    {
        public int Length;

        public MaxLengthAttribute(int length)
        {
            Length = length;
        }
    }
}
