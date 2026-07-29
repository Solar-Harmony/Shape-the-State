using System;
using System.Collections.Generic;
using ShapeTheState.Crowd;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.GameplayEditor;

[CustomEditor(typeof(ModularCrowdRenderer))]
public class ModularCrowdRendererEditor : Editor
{
    private SerializedProperty _modulesProp;
    private int _removeIndex = -1;

    private void OnEnable()
    {
        _modulesProp = serializedObject.FindProperty("_modules");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawSharedProperties();
        DrawModuleList();
        serializedObject.ApplyModifiedProperties();

        if (_removeIndex >= 0)
        {
            _modulesProp.DeleteArrayElementAtIndex(_removeIndex);
            _removeIndex = -1;
            serializedObject.ApplyModifiedProperties();
        }
    }

    private void DrawSharedProperties()
    {
        EditorGUILayout.LabelField("Shared Settings", EditorStyles.boldLabel);

        EditorGUILayout.PropertyField(serializedObject.FindProperty("_boundsSpline"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_splineSampleCount"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_material"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_sprites"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_sortingLayerID"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_orderInLayer"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_maxInstances"));

        EditorGUILayout.Space(8);
    }

    private void DrawModuleList()
    {
        EditorGUILayout.LabelField("Modules", EditorStyles.boldLabel);
        EditorGUILayout.Space(2);

        for (int i = 0; i < _modulesProp.arraySize; i++)
        {
            var element = _modulesProp.GetArrayElementAtIndex(i);
            var managedRef = element.managedReferenceValue;
            if (managedRef is not CrowdModule module)
                continue;

            DrawModuleElement(element, module, i);
        }

        EditorGUILayout.Space(4);
        DrawAddButton();
    }

    private void DrawModuleElement(SerializedProperty element, CrowdModule module, int index)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.BeginHorizontal();

        var enabledProp = element.FindPropertyRelative("Enabled");
        if (enabledProp != null)
            enabledProp.boolValue = EditorGUILayout.ToggleLeft(
                module.DisplayName, enabledProp.boolValue, EditorStyles.boldLabel);
        else
            EditorGUILayout.LabelField(module.DisplayName, EditorStyles.boldLabel);

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("↑", GUILayout.Width(22)) && index > 0)
            _modulesProp.MoveArrayElement(index, index - 1);

        if (GUILayout.Button("↓", GUILayout.Width(22)) && index < _modulesProp.arraySize - 1)
            _modulesProp.MoveArrayElement(index, index + 1);

        if (GUILayout.Button("✕", GUILayout.Width(22)))
        {
            if (EditorUtility.DisplayDialog("Remove Module",
                    $"Remove '{module.DisplayName}'?", "Remove", "Cancel"))
                _removeIndex = index;
        }

        EditorGUILayout.EndHorizontal();

        if (enabledProp == null || enabledProp.boolValue)
        {
            EditorGUI.indentLevel++;
            var child = element.Copy();
            var end = child.GetEndProperty();
            bool enterChildren = true;
            while (child.NextVisible(enterChildren) && !SerializedProperty.EqualContents(child, end))
            {
                if (child.name == "Enabled")
                    continue;
                EditorGUILayout.PropertyField(child, true);
                enterChildren = false;
            }
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.EndVertical();

        if (index < _modulesProp.arraySize - 1)
            EditorGUILayout.Space(2);
    }

    private void DrawAddButton()
    {
        var rect = EditorGUILayout.GetControlRect();
        if (GUI.Button(rect, "Add Module"))
        {
            var menu = new GenericMenu();
            foreach (var t in GetModuleTypes())
            {
                var label = ObjectNames.NicifyVariableName(t.Name);
                menu.AddItem(new GUIContent(label), false, () =>
                {
                    var instance = Activator.CreateInstance(t);
                    _modulesProp.arraySize++;
                    var elem = _modulesProp.GetArrayElementAtIndex(_modulesProp.arraySize - 1);
                    elem.managedReferenceValue = instance;
                    serializedObject.ApplyModifiedProperties();
                });
            }
            menu.ShowAsContext();
        }
    }

    private static Type[] GetModuleTypes()
    {
        var result = new List<Type>();
        foreach (var t in TypeCache.GetTypesDerivedFrom<CrowdModule>())
        {
            if (t.IsAbstract || t.IsGenericType)
                continue;
            result.Add(t);
        }
        result.Sort((a, b) => string.Compare(
            ObjectNames.NicifyVariableName(a.Name),
            ObjectNames.NicifyVariableName(b.Name),
            StringComparison.Ordinal));
        return result.ToArray();
    }
}
