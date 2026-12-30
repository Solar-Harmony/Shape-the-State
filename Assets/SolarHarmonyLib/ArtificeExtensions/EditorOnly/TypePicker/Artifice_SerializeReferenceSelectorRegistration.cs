using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArtificeToolkit.Editor;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

#if CUSTOM_ARTIFICE
namespace SolarHarmony.ArtificeToolkitExtensions.Editor
{
    /// <summary>
    /// Registers the <see cref="TypePickerAttribute"/> searchable selector into Artifice's
    /// <see cref="Artifice_SerializeReferenceSelector"/> extension hook. Registered on load so the hook is
    /// active before any inspector is built.
    /// </summary>
    [InitializeOnLoad]
    public static class Artifice_SerializeReferenceSelectorRegistration
    {
        static Artifice_SerializeReferenceSelectorRegistration()
        {
            Artifice_SerializeReferenceSelector.RequiresSelector = RequiresSelector;
            Artifice_SerializeReferenceSelector.TryCreate = TryCreate;
        }

        private static bool RequiresSelector(SerializedProperty property) => GetTypePickerAttribute(property) != null;

        private static VisualElement TryCreate(SerializedProperty property, IReadOnlyDictionary<string, Type> typeMap, Action<Type> onSelect)
        {
            var typePicker = GetTypePickerAttribute(property);
            if (typePicker == null)
                return null;

            // Mirror Unity's DropdownField structure so the selector reads as a dropdown, not a button.
            var searchField = new VisualElement();
            searchField.AddToClassList(BaseField<object>.alignedFieldUssClassName);
            searchField.AddToClassList("unity-base-field");
            searchField.AddToClassList("unity-base-popup-field");
            searchField.AddToClassList("unity-popup-field");
            searchField.style.flexGrow = 1;

            var fieldLabel = new Label(property.displayName);
            fieldLabel.AddToClassList(BaseField<object>.labelUssClassName);
            searchField.Add(fieldLabel);

            var input = new VisualElement();
            input.AddToClassList(BaseField<object>.inputUssClassName);
            input.AddToClassList("unity-base-popup-field__input");
            input.AddToClassList("unity-popup-field__input");
            searchField.Add(input);

            var valueLabel = new Label();
            valueLabel.AddToClassList("unity-base-popup-field__text");
            valueLabel.pickingMode = PickingMode.Ignore;
            input.Add(valueLabel);

            var arrow = new VisualElement();
            arrow.AddToClassList("unity-base-popup-field__arrow");
            arrow.pickingMode = PickingMode.Ignore;
            input.Add(arrow);

            void SetLabel(string label)
            {
                valueLabel.text = label;
                valueLabel.style.color = label == "<None>" ? Color.red : StyleKeyword.Null;
            }

            input.RegisterCallback<PointerDownEvent>(evt =>
            {
                // Anchor the popup to the bottom-left of the dropdown input.
                var rect = input.worldBound;
                var anchor = GUIUtility.GUIToScreenRect(rect).position + new Vector2(0, rect.height);
                var context = new SearchWindowContext(anchor + new Vector2(120, 16));
                var provider = Artifice_ManagedReferenceSearchProvider.Create(new List<Type>(typeMap.Values), onSelect);
                SearchWindow.Open(context, provider);
            });

            SetLabel(GetLabel(property));

            searchField.TrackPropertyValue(property, trackedProperty =>
            {
                trackedProperty.serializedObject.Update();
                SetLabel(GetLabel(trackedProperty));
            });

            return searchField;
        }

        private static string GetLabel(SerializedProperty property)
        {
            if (property.managedReferenceValue != null)
                return Artifice_ManagedReferenceSearchProvider.GetDisplayName(property.managedReferenceValue.GetType());
            return "<None>";
        }

        /// <summary> Returns the <c>TypePickerAttribute</c> on the field (or its array parent), or null. </summary>
        private static TypePickerAttribute GetTypePickerAttribute(SerializedProperty property)
        {
            var attribute = FindTypePicker(property.GetAttributes());
            if (attribute != null)
                return attribute;

            // Array element properties do not resolve to the declaring field; walk up to it.
            var parent = property.FindParentProperty();
            for (var depth = 0; parent != null && depth < 4; depth++)
            {
                attribute = FindTypePicker(parent.GetAttributes());
                if (attribute != null)
                    return attribute;
                parent = parent.FindParentProperty();
            }

            return null;
        }

        private static TypePickerAttribute FindTypePicker(IEnumerable<Attribute> attributes)
        {
            return attributes != null ? attributes.OfType<TypePickerAttribute>().FirstOrDefault() : null;
        }
    }
}
#endif
