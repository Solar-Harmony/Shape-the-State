using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.Visuals")]
public class RenderBoundsProvider : IBoundsProvider
{
    public Bounds ComputeBounds(Transform obj)
    {
        return obj
            .GetComponentsInChildren<Renderer>()
            .Select(c => c.bounds)
            .Aggregate((b1, b2) =>
            {
                b1.Encapsulate(b2);
                return b1;
            });
    }
}