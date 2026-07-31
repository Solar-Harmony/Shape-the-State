using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Crowd;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.CrowdCore.Editor;

public class CrowdDebugWindow : EditorWindow
{
    private Vector2 _scroll;

    [MenuItem("Window/Shape the State/Crowd Debug")]
    public static void ShowWindow()
    {
        var window = GetWindow<CrowdDebugWindow>("Crowd Debug");
        window.minSize = new Vector2(400, 300);
        window.Show();
    }

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        var renderers = FindObjectsByType<ModularCrowdRenderer>(FindObjectsSortMode.None);

        if (renderers.Length == 0)
        {
            EditorGUILayout.HelpBox("No ModularCrowdRenderer in scene.", MessageType.Info);
            EditorGUILayout.EndScrollView();
            return;
        }

        foreach (var renderer in renderers)
            DrawRenderer(renderer);

        EditorGUILayout.EndScrollView();

        if (Application.isPlaying)
            Repaint();
    }

    private void DrawRenderer(ModularCrowdRenderer renderer)
    {
        var ctx = renderer.Context;
        if (ctx == null)
        {
            EditorGUILayout.LabelField(renderer.name, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Context is null (not yet initialized or disposed).", MessageType.Warning);
            EditorGUILayout.Space(8);
            return;
        }

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(renderer.name, EditorStyles.boldLabel);

        using (new EditorGUI.IndentLevelScope())
        {
            EditorGUILayout.LabelField("Counts", EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField($"Active: {ctx.ActiveCount} / Spawned: {ctx.SpawnedCount} / Max: {ctx.MaxInstances}");
            EditorGUILayout.LabelField($"Visible (after portal): {ctx.VisibleCount[0]}");
            EditorGUILayout.LabelField($"Sprites: {ctx.SpriteCount}");

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Bounds", EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField($"Area: {ctx.AreaBounds}");
            if (renderer.Context.BoundsArea != null)
                EditorGUILayout.LabelField($"Points: {renderer.Context.BoundsArea.PointCount}, Valid: {renderer.Context.BoundsArea.IsValid}");

            EditorGUILayout.Space(4);
            DrawModules(renderer);
            DrawComponents(ctx);
            DrawBehaviorInfo(ctx);
        }

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(8);
    }

    private void DrawModules(ModularCrowdRenderer renderer)
    {
        EditorGUILayout.LabelField("Modules", EditorStyles.miniBoldLabel);
        foreach (var m in renderer.Modules)
        {
            bool wasEnabled = m.Enabled;
            EditorGUILayout.BeginHorizontal();
            var style = wasEnabled ? EditorStyles.label : new GUIStyle(EditorStyles.label) { normal = { textColor = Color.gray } };
            EditorGUILayout.LabelField($"  {m.DisplayName} ({m.GetType().Name})", style);
            EditorGUILayout.LabelField(wasEnabled ? "ON" : "OFF", wasEnabled ? EditorStyles.miniBoldLabel : EditorStyles.miniLabel, GUILayout.Width(30));
            EditorGUILayout.EndHorizontal();

            if (wasEnabled && m.DependsOn.Length > 0)
            {
                using (new EditorGUI.IndentLevelScope(2))
                    EditorGUILayout.LabelField($"Depends on: {string.Join(", ", m.DependsOn.Select(t => t.Name))}", EditorStyles.miniLabel);
            }
            if (m.InterchangeableWith.Length > 0)
            {
                using (new EditorGUI.IndentLevelScope(2))
                    EditorGUILayout.LabelField($"Interchangeable with: {string.Join(", ", m.InterchangeableWith.Select(t => t.Name))}", EditorStyles.miniLabel);
            }
        }
    }

    private void DrawComponents(CrowdContext ctx)
    {
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Registered Components", EditorStyles.miniBoldLabel);

        if (ctx.TryGet<TopologicalRoadGraphData>(out var graph))
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("TopologicalRoadGraphData", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"  Nodes: {graph.NodeCount}");
            EditorGUILayout.LabelField($"  Edges: {graph.EdgeCount}");

            int active = 0, fadingIn = 0, fadingOut = 0, inactive = 0;
            for (int i = 0; i < ctx.ActiveCount; i++)
            {
                switch (graph.EntityLifecycleState[i])
                {
                    case EntityLifecycle.Active: active++; break;
                    case EntityLifecycle.FadingIn: fadingIn++; break;
                    case EntityLifecycle.FadingOut: fadingOut++; break;
                    case EntityLifecycle.Inactive: inactive++; break;
                }
            }
            EditorGUILayout.LabelField($"  Active:{active} FadingIn:{fadingIn} FadingOut:{fadingOut} Inactive:{inactive}");
            EditorGUILayout.EndVertical();
        }
        else
        {
            EditorGUILayout.LabelField("  TopologicalRoadGraphData: NOT REGISTERED");
        }

        EditorGUILayout.LabelField($"  SpawnModuleData: {(HasComponentByName(ctx, "SpawnModuleData") ? "registered" : "NOT REGISTERED")}");

        if (ctx.TryGet<WanderBehaviorData>(out var wd))
            EditorGUILayout.LabelField($"  WanderBehaviorData: registered (lifespan {wd.MinLifespan:F0}-{wd.MaxLifespan:F0}s, visible {wd.VisibleFraction:P0})");
        else
            EditorGUILayout.LabelField("  WanderBehaviorData: NOT REGISTERED");
    }

    private void DrawBehaviorInfo(CrowdContext ctx)
    {
        if (!ctx.TryGet<TopologicalRoadGraphData>(out var graph))
            return;

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Entity States", EditorStyles.miniBoldLabel);

        int roadCount = 0;
        int plazaCount = 0;
        for (int i = 0; i < graph.EdgeCount; i++)
        {
            if (graph.EdgeType[i] == BehaviorType.Plaza)
                plazaCount++;
            else
                roadCount++;
        }

        EditorGUILayout.LabelField($"  Road edges: {roadCount}");
        EditorGUILayout.LabelField($"  Plaza edges: {plazaCount}");

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Entity Edge Distribution", EditorStyles.miniBoldLabel);

        var edgeCounts = new Dictionary<int, int>();
        for (int i = 0; i < ctx.ActiveCount; i++)
        {
            int ei = graph.EntityEdgeIndex[i];
            edgeCounts.TryGetValue(ei, out int c);
            edgeCounts[ei] = c + 1;
        }

        foreach (var kvp in edgeCounts.OrderByDescending(k => k.Value).Take(5))
        {
            var eType = graph.EdgeType[kvp.Key];
            EditorGUILayout.LabelField($"  Edge[{kvp.Key}] ({eType}): {kvp.Value} entities");
        }
    }

    private static bool HasComponentByName(CrowdContext ctx, string typeName)
    {
        var componentsField = typeof(CrowdContext).GetField("_components",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (componentsField == null)
            return false;

        if (componentsField.GetValue(ctx) is not System.Collections.IDictionary dict)
            return false;

        foreach (System.Collections.DictionaryEntry entry in dict)
        {
            if (entry.Key is System.Type t && t.Name == typeName)
                return true;
        }
        return false;
    }
}
