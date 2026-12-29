using ArtificeToolkit.Editor.Artifice_CustomAttributeDrawers;
using UnityEditor;
using UnityEngine.UIElements;

namespace SolarHarmony.ArtificeToolkitExtensions.Editor
{
    [Artifice_CustomAttributeDrawer(typeof(HorizontalLineAttribute))]
    public class Artifice_CustomAttributeDrawer_HorizontalLineAttribute : Artifice_CustomAttributeDrawer
    {
        public override VisualElement OnPrePropertyGUI(SerializedProperty property)
        {
            var attribute = (HorizontalLineAttribute)Attribute;
            var line = new VisualElement
            {
                name = "Horizontal Line",
                pickingMode = PickingMode.Ignore,
                style =
                {
                    height = 1f,
                    marginTop = attribute.Spacing,
                    marginBottom = attribute.Spacing,
                    backgroundColor = new UnityEngine.Color(0.5f, 0.5f, 0.5f, 0.5f)
                }
            };

            return line;
        }
    }
}
