using System.Collections.Generic;

namespace ShapeTheState.Gameplay;

public interface IRandom
{
    public float Value01 { get; }
    public int Range(int minInclusive, int maxExclusive);
    public float Range(float minInclusive, float maxInclusive);
    public T Item<T>(IReadOnlyList<T> list);
}

public class UnityRandom : IRandom
{
    public float Value01 => UnityEngine.Random.value;
    public int Range(int minInclusive, int maxExclusive) => UnityEngine.Random.Range(minInclusive, maxExclusive);
    public float Range(float minInclusive, float maxInclusive) => UnityEngine.Random.Range(minInclusive, maxInclusive);
    public T Item<T>(IReadOnlyList<T> list) => list[Range(0, list.Count)];
}