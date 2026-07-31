using System;
using System.Collections.Generic;
using ShapeTheState.Crowd;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.CrowdCore.Editor;

[CustomEditor(typeof(ModularCrowdRenderer))]
public class CrowdRendererEditor : UnityEditor.Editor
{
    private SerializedProperty _modulesProp;
    private int _removeIndex = -1;
    private (int from, int to) _moveIndices = (-1, -1);

    private void OnEnable()
    {
        _modulesProp = serializedObject.FindProperty("_modules");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawSharedProperties();
        DrawDependencyWarnings();
        DrawModuleList();
        serializedObject.ApplyModifiedProperties();

        if (_removeIndex >= 0)
        {
            _modulesProp.DeleteArrayElementAtIndex(_removeIndex);
            _removeIndex = -1;
            serializedObject.ApplyModifiedProperties();
        }

        if (_moveIndices.from >= 0)
        {
            _modulesProp.MoveArrayElement(_moveIndices.from, _moveIndices.to);
            _moveIndices = (-1, -1);
            serializedObject.ApplyModifiedProperties();
        }
    }

    private void DrawSharedProperties()
    {
        EditorGUILayout.LabelField("Shared Settings", EditorStyles.boldLabel);

        EditorGUILayout.PropertyField(serializedObject.FindProperty("_boundsSpline"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_splineSampleCount"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_sprites"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_spritesFaceRight"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_material"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_sortingLayerID"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_orderInLayer"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_maxInstances"));

        EditorGUILayout.Space(8);
    }

    private void DrawDependencyWarnings()
    {
        if (_modulesProp.arraySize == 0)
            return;

        var presentTypes = new HashSet<Type>();
        var moduleMap = new Dictionary<Type, CrowdModule>();
        var enabledMap = new Dictionary<Type, bool>();

        for (int i = 0; i < _modulesProp.arraySize; i++)
        {
            var elem = _modulesProp.GetArrayElementAtIndex(i);
            if (elem.managedReferenceValue is CrowdModule module)
            {
                presentTypes.Add(module.GetType());
                moduleMap[module.GetType()] = module;
                var ep = elem.FindPropertyRelative("Enabled");
                enabledMap[module.GetType()] = ep != null && ep.boolValue;
            }
        }

        var warnings = new List<string>();

        foreach (var (type, module) in moduleMap)
        {
            foreach (var depType in module.DependsOn)
            {
                if (!presentTypes.Contains(depType))
                {
                    warnings.Add($"'{module.DisplayName}' requires '{depType.Name}' but it is not in the module list.");
                }
                else if (enabledMap.TryGetValue(depType, out var depEnabled) && !depEnabled && enabledMap[type])
                {
                    if (!HasEnabledInterchangeable(depType, moduleMap, enabledMap))
                    {
                        warnings.Add($"'{module.DisplayName}' requires '{depType.Name}' but it is disabled.");
                    }
                }
            }
        }

        if (warnings.Count > 0)
        {
            EditorGUILayout.HelpBox(string.Join("\n", warnings), MessageType.Warning);
            EditorGUILayout.Space(4);
        }
    }

    private static bool HasEnabledInterchangeable(Type depType, Dictionary<Type, CrowdModule> moduleMap, Dictionary<Type, bool> enabledMap)
    {
        foreach (var (otherType, otherModule) in moduleMap)
        {
            if (!enabledMap.TryGetValue(otherType, out var otherEnabled) || !otherEnabled)
                continue;

            foreach (var interchangeableType in otherModule.InterchangeableWith)
            {
                if (interchangeableType == depType)
                    return true;
            }
        }

        return false;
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
        bool blocked = false;
        if (enabledProp != null)
        {
            bool wasEnabled = enabledProp.boolValue;
            bool newEnabled = EditorGUILayout.ToggleLeft(
                module.DisplayName, wasEnabled, EditorStyles.boldLabel);

            if (wasEnabled && !newEnabled && HasEnabledDependent(module.GetType(), index))
            {
                newEnabled = true;
                blocked = true;
            }

            enabledProp.boolValue = newEnabled;
        }
        else
            EditorGUILayout.LabelField(module.DisplayName, EditorStyles.boldLabel);

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("↑", GUILayout.Width(22)) && index > 0)
            _moveIndices = (index, index - 1);

        if (GUILayout.Button("↓", GUILayout.Width(22)) && index < _modulesProp.arraySize - 1)
            _moveIndices = (index, index + 1);

        if (GUILayout.Button("✕", GUILayout.Width(22)))
        {
            if (EditorUtility.DisplayDialog("Remove Module",
                    $"Remove '{module.DisplayName}'?", "Remove", "Cancel"))
                _removeIndex = index;
        }

        EditorGUILayout.EndHorizontal();

        if (blocked)
        {
            var depNames = GetEnabledDependentNames(module.GetType(), index);
            EditorGUILayout.LabelField(
                $"Cannot disable — required by: {string.Join(", ", depNames)}",
                EditorStyles.miniLabel);
        }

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
            var presentTypes = GetPresentModuleTypes();
            foreach (var t in GetModuleTypes())
            {
                var label = ObjectNames.NicifyVariableName(t.Name);
                if (presentTypes.Contains(t))
                    menu.AddDisabledItem(new GUIContent(label), false);
                else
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

    private bool HasEnabledDependent(Type moduleType, int skipIndex)
    {
        for (int i = 0; i < _modulesProp.arraySize; i++)
        {
            if (i == skipIndex)
                continue;

            var elem = _modulesProp.GetArrayElementAtIndex(i);
            if (elem.managedReferenceValue is not CrowdModule m)
                continue;

            var ep = elem.FindPropertyRelative("Enabled");
            if (ep == null || !ep.boolValue)
                continue;

            foreach (var depType in m.DependsOn)
            {
                if (depType == moduleType)
                    return true;
            }
        }

        return false;
    }

    private List<string> GetEnabledDependentNames(Type moduleType, int skipIndex)
    {
        var names = new List<string>();

        for (int i = 0; i < _modulesProp.arraySize; i++)
        {
            if (i == skipIndex)
                continue;

            var elem = _modulesProp.GetArrayElementAtIndex(i);
            if (elem.managedReferenceValue is not CrowdModule m)
                continue;

            var ep = elem.FindPropertyRelative("Enabled");
            if (ep == null || !ep.boolValue)
                continue;

            foreach (var depType in m.DependsOn)
            {
                if (depType == moduleType)
                {
                    names.Add(m.DisplayName);
                    break;
                }
            }
        }

        return names;
    }

    private HashSet<Type> GetPresentModuleTypes()
    {
        var types = new HashSet<Type>();
        for (int i = 0; i < _modulesProp.arraySize; i++)
        {
            var elem = _modulesProp.GetArrayElementAtIndex(i);
            if (elem.managedReferenceValue != null)
                types.Add(elem.managedReferenceValue.GetType());
        }
        return types;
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