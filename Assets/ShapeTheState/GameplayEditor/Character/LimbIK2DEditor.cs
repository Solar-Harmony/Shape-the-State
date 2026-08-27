using ShapeTheState.Gameplay.Character;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.GameplayEditor.Character;

[CustomEditor(typeof(LimbIKSolver2D))]
public class LimbIK2DEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_upperBone"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_lowerBone"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_effector"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_target"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_bendSide"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("_weight"));
        serializedObject.ApplyModifiedProperties();
    }

    internal static void DrawSolver(LimbIKSolver2D solver, bool primary)
    {
        var so = new SerializedObject(solver);
        var upper = so.FindProperty("_upperBone").objectReferenceValue as Transform;
        var lower = so.FindProperty("_lowerBone").objectReferenceValue as Transform;
        var effector = so.FindProperty("_effector").objectReferenceValue as Transform;
        var target = so.FindProperty("_target").objectReferenceValue as Transform;
        if (upper == null || lower == null || effector == null || target == null)
            return;

        float alpha = primary ? 1f : 0.45f;

        Handles.color = new Color(0f, 1f, 0.6f, alpha);
        Handles.DrawLine(upper.position, lower.position);
        Handles.DrawLine(lower.position, effector.position);

        Handles.color = new Color(1f, 0.6f, 0f, alpha);
        Handles.DrawDottedLine(effector.position, target.position, 4f);

        Vector3 pos = target.position;
        float z = pos.z;
        EditorGUI.BeginChangeCheck();
        pos = Handles.PositionHandle(pos, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            pos.z = z;
            Undo.RecordObject(target, "Move IK target");
            target.position = pos;
        }

        if (primary)
        {
            Handles.color = Color.yellow;
            Handles.Label(target.position + Vector3.up * 0.6f, solver.name);
        }
    }
}

[InitializeOnLoad]
internal static class LimbIK2DSceneGui
{
    static LimbIK2DSceneGui()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private static void OnSceneGUI(SceneView view)
    {
        var solvers = Object.FindObjectsByType<LimbIKSolver2D>(FindObjectsSortMode.None);
        if (solvers.Length == 0)
            return;

        foreach (var solver in solvers)
        {
            bool primary = Selection.activeGameObject != null
                           && (Selection.activeGameObject.transform == solver.transform
                               || Selection.activeGameObject.transform == solver.transform.root);
            LimbIK2DEditor.DrawSolver(solver, primary);
        }
    }
}
