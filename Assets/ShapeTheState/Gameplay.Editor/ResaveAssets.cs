using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ShapeTheState.Gameplay.Editor;

public static class ResaveAssets
{
    [MenuItem("Assets/Resave", false, 1000)]
    private static void Resave()
    {
        var paths = GetScriptableObjectPaths();
        if (paths.Length == 0)
        {
            Debug.Log("Resave: No ScriptableObjects found in selection.");
            return;
        }

        try
        {
            AssetDatabase.StartAssetEditing();
            foreach (var path in paths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset != null)
                    EditorUtility.SetDirty(asset);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Resave: Re-saved {paths.Length} ScriptableObject(s).");
    }

    [MenuItem("Assets/Resave", true)]
    private static bool ResaveValidate()
    {
        if (Selection.assetGUIDs.Length == 0)
            return false;

        foreach (var guid in Selection.assetGUIDs)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(path))
                return true;
            if (AssetDatabase.LoadAssetAtPath<Object>(path) is ScriptableObject)
                return true;
        }

        return false;
    }

    private static string[] GetScriptableObjectPaths()
    {
        var result = new List<string>();
        foreach (var guid in Selection.assetGUIDs)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(path))
            {
                var assetGuids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { path });
                foreach (var assetGuid in assetGuids)
                    result.Add(AssetDatabase.GUIDToAssetPath(assetGuid));
            }
            else
            {
                result.Add(path);
            }
        }

        return result.ToArray();
    }
}