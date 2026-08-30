using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals;

public interface IBoundsProvider
{
    Bounds ComputeBounds(Transform obj);
}