using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[MovedFrom(false, "ShapeTheState.Gameplay.Visuals")]
public interface IBoundsProvider
{
    Bounds ComputeBounds(Transform obj);
}