using UnityEngine;
using UnityEngine.Splines;

namespace SolarHarmony.Crowd2D;

public class RoadNetwork : MonoBehaviour
{
    public bool ShowIndices;
    public bool ShowGizmoPoints;

    public const string PlazaRoleKey = "SplineRole";

    public bool IsPlaza(int splineIndex)
    {
        var container = GetComponent<SplineContainer>();
        if (container == null || splineIndex < 0 || splineIndex >= container.Splines.Count)
            return false;

        var keys = container[splineIndex].GetIntDataKeys();
        foreach (var key in keys)
        {
            if (key == PlazaRoleKey)
                return true;
        }
        return false;
    }

    public void SetPlaza(int splineIndex, bool plaza)
    {
        var container = GetComponent<SplineContainer>();
        if (container == null)
            return;

        var spline = container[splineIndex];
        if (plaza)
            spline.SetIntData(PlazaRoleKey, new SplineData<int>(1));
        else
            spline.RemoveIntData(PlazaRoleKey);
    }
}
