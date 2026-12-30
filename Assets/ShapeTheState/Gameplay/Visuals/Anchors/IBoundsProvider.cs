using UnityEngine;

namespace ShapeTheState.Gameplay;

public interface IBoundsProvider
{
    Bounds ComputeBounds(Transform obj);
}