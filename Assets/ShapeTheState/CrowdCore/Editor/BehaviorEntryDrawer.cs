using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Crowd;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.CrowdCore.Editor;

[CustomPropertyDrawer(typeof(BehaviorEntry))]
public class BehaviorEntryDrawer : PropertyDrawer
{
    private static List<Type> _cachedTypes;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (_cachedTypes == null)
        {
            _cachedTypes = TypeCache.GetTypesDerivedFrom<CrowdBehavior>()
                .Where(t => !t.IsAbstract && !t.IsInterface && !t.IsSubclassOf(typeof(MonoBehaviour)))
                .OrderBy(t => t.Name)
                .ToList();
        }

        var behaviorProp = property.FindPropertyRelative("Behavior");
        var ratioProp = property.FindPropertyRelative("Ratio");

        var entryRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight * 2 + 2);
        EditorGUI.LabelField(new Rect(entryRect.x, entryRect.y, entryRect.width, EditorGUIUtility.singleLineHeight), label);

        var typeRect = new Rect(entryRect.x, entryRect.y + EditorGUIUtility.singleLineHeight + 2, entryRect.width * 0.5f, EditorGUIUtility.singleLineHeight);
        var ratioRect = new Rect(typeRect.xMax + 4, typeRect.y, entryRect.width * 0.5f - 4, EditorGUIUtility.singleLineHeight);

        var currentType = behaviorProp.managedReferenceValue?.GetType();
        int currentIndex = currentType != null ? _cachedTypes.IndexOf(currentType) : -1;

        var typeNames = new List<string> { "None" };
        typeNames.AddRange(_cachedTypes.Select(t => ObjectNames.NicifyVariableName(t.Name)));

        int newIndex = EditorGUI.Popup(typeRect, "Behavior", currentIndex + 1, typeNames.ToArray()) - 1;

        if (newIndex != currentIndex)
        {
            if (newIndex < 0)
                behaviorProp.managedReferenceValue = null;
            else
                behaviorProp.managedReferenceValue = Activator.CreateInstance(_cachedTypes[newIndex]);

            behaviorProp.serializedObject.ApplyModifiedProperties();
        }

        EditorGUI.PropertyField(ratioRect, ratioProp, GUIContent.none);

        if (behaviorProp.managedReferenceValue != null)
        {
            EditorGUI.indentLevel++;
            var childRect = new Rect(position.x, ratioRect.yMax + 2, position.width, EditorGUIUtility.singleLineHeight);
            var child = behaviorProp.Copy();
            var end = child.GetEndProperty();
            bool enterChildren = true;
            while (child.NextVisible(enterChildren) && !SerializedProperty.EqualContents(child, end))
            {
                EditorGUI.PropertyField(childRect, child, true);
                childRect.y += EditorGUIUtility.singleLineHeight + 2;
                enterChildren = false;
            }
            EditorGUI.indentLevel--;
        }
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        var behaviorProp = property.FindPropertyRelative("Behavior");
        float height = EditorGUIUtility.singleLineHeight * 2 + 4;

        if (behaviorProp.managedReferenceValue != null)
        {
            var child = behaviorProp.Copy();
            var end = child.GetEndProperty();
            bool enterChildren = true;
            while (child.NextVisible(enterChildren) && !SerializedProperty.EqualContents(child, end))
            {
                height += EditorGUIUtility.singleLineHeight + 2;
                enterChildren = false;
            }
        }

        return height;
    }
}
