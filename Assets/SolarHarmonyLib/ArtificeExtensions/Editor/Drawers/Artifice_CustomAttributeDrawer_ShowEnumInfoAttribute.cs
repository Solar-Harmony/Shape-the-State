using System;
using System.ComponentModel;
using System.Reflection;
using ArtificeToolkit.Attributes;
using ArtificeToolkit.Editor;
using ArtificeToolkit.Editor.Artifice_CustomAttributeDrawers;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace SolarHarmony.ArtificeToolkitExtensions.Editor
{
    [Artifice_CustomAttributeDrawer(typeof(ShowEnumInfoAttribute))]
    public class Artifice_CustomAttributeDrawer_ShowEnumInfoAttribute : Artifice_CustomAttributeDrawer
    {
        public override VisualElement OnPostPropertyGUI(SerializedProperty property)
        {
            property.serializedObject.Update();

            if (property.propertyType != SerializedPropertyType.Enum)
                return null;

            var container = new VisualElement();
            container.AddToClassList("enum-info-container");

            var label = new Label();
            label.AddToClassList("enum-info-label");
            label.style.unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleRight);
            label.style.unityFontStyleAndWeight = new StyleEnum<FontStyle>(FontStyle.BoldAndItalic);
            container.Add(label);

            UpdateLabel(property, label);

            label.TrackPropertyValue(property, _ => UpdateLabel(property, label));

            return container;
        }

        private static void UpdateLabel(SerializedProperty property, Label label)
        {
            property.serializedObject.Update();

            var enumType = property.GetTargetType();
            if (enumType == null || !enumType.IsEnum || property.enumValueIndex < 0)
            {
                label.text = "";
                return;
            }

            var enumName = Enum.GetName(enumType, property.enumValueIndex) ?? string.Empty;
            var fieldInfo = enumType.GetField(enumName);
            var descriptionAttr = fieldInfo?.GetCustomAttribute<DescriptionAttribute>();

            label.text = descriptionAttr?.Description ?? "";
        }
    }
}
