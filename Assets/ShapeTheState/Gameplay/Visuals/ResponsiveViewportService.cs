using System.Linq;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals;

public class ResponsiveViewportService
{
    public Bounds ComputeActorBounds(GameObject actor)
    {
        var renderers = actor.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return default;

        return renderers
            .Where(r => r.enabled)
            .Select(r => r.bounds)
            .Aggregate((r1, r2) =>
            {
                r1.Encapsulate(r2);
                return r1;
            });
    }
    
    
}