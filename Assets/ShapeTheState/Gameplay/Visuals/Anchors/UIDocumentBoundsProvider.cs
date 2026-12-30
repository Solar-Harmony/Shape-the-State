using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.UIElements;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.Visuals")]
public class UIDocumentBoundsProvider : IBoundsProvider
{
    public Bounds ComputeBounds(Transform obj)
    {
        var doc = obj.GetComponent<UIDocument>();
        Rect rect = doc.rootVisualElement.worldBound;
        if (float.IsNaN(rect.width) || float.IsNaN(rect.height))
            return new Bounds();
        
        return new Bounds(rect.center, rect.size);
    }
}