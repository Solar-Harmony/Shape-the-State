using ShapeTheState.Gameplay.World.Crowd;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.GameplayEditor;

[CustomPropertyDrawer(typeof(SortingLayerIDAttribute))]
public class SortingLayerIDDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.Integer)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        SortingLayer[] layers = SortingLayer.layers;
        var names = new string[layers.Length];
        int currentIndex = 0;
        for (int i = 0; i < layers.Length; i++)
        {
            names[i] = layers[i].name;
            if (layers[i].id == property.intValue)
                currentIndex = i;
        }

        EditorGUI.BeginProperty(position, label, property);
        int newIndex = EditorGUI.Popup(position, label.text, currentIndex, names);
        if (newIndex >= 0 && newIndex < layers.Length)
            property.intValue = layers[newIndex].id;
        EditorGUI.EndProperty();
    }
}
