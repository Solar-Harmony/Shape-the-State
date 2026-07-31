using System.Collections.Generic;
using ShapeTheState.Crowd;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace ShapeTheState.CrowdCore.Editor;

[CustomEditor(typeof(RoadNetwork))]
public class RoadNetworkEditor : UnityEditor.Editor
{
    private SerializedProperty _showIndicesProp;
    private SerializedProperty _showGizmoPointsProp;
    private SplineContainer _container;

    private void OnEnable()
    {
        _showIndicesProp = serializedObject.FindProperty("ShowIndices");
        _showGizmoPointsProp = serializedObject.FindProperty("ShowGizmoPoints");
        _container = ((RoadNetwork)target).GetComponent<SplineContainer>();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(_showIndicesProp);
        EditorGUILayout.PropertyField(_showGizmoPointsProp);

        if (_container == null)
        {
            EditorGUILayout.HelpBox("No SplineContainer found on this GameObject.", MessageType.Warning);
            serializedObject.ApplyModifiedProperties();
            return;
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Closed Splines", EditorStyles.boldLabel);

        var closedSplines = new List<int>();
        for (int i = 0; i < _container.Splines.Count; i++)
        {
            if (_container[i].Closed)
                closedSplines.Add(i);
        }

        if (closedSplines.Count == 0)
        {
            EditorGUILayout.HelpBox("No closed splines in this container.", MessageType.Info);
        }
        else
        {
            var rn = (RoadNetwork)target;

            foreach (int si in closedSplines)
            {
                bool isPlaza = rn.IsPlaza(si);
                EditorGUI.BeginChangeCheck();

                bool newPlaza = EditorGUILayout.ToggleLeft(
                    $"Spline [{si}] - {(isPlaza ? "Plaza" : "Road")}",
                    isPlaza);

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_container, "Toggle Spline Role");
                    rn.SetPlaza(si, newPlaza);
                    EditorUtility.SetDirty(_container);
                    SceneView.RepaintAll();
                }
            }
        }

        serializedObject.ApplyModifiedProperties();
    }
}
