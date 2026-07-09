using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue;

/// <summary>
/// A collection optimised for O(1) removal and random access, at the cost of more memory usage.
/// </summary>
/// <typeparam name="T"></typeparam>
public class IndexedSet<T> : IEnumerable<T> where T : class
{
    private readonly List<T> _elements = [];
    private readonly Dictionary<T, int> _elementToIndex = [];

    public int Count => _elements.Count;

    public IndexedSet() {}
    public IndexedSet(IEnumerable<T> elements)
    {
        foreach (T element in elements)
        {
            Add(element);
        }
    }
    
    // O(1)
    public T GetRandom()
    {
        if (_elements.Count == 0)
            throw new InvalidOperationException("Set is empty.");
        
        int index = UnityEngine.Random.Range(0, _elements.Count);
        return _elements[index];
    }
    
    // O(1)
    public bool Contains(T element)
    {
        return _elementToIndex.ContainsKey(element);
    }
    
    // Adds to the end of the collection. O(1)
    public void Add(T element)
    {
        Debug.Assert(!_elementToIndex.ContainsKey(element));
        _elements.Add(element);
        _elementToIndex.Add(element, _elements.Count - 1);
    }
     
    // O(1)
    public void Remove(T element)
    {
        int idx = _elementToIndex[element];
        int lastIdx = _elements.Count - 1;
        if (idx == lastIdx)
        {
            _elements.RemoveAt(lastIdx);
            _elementToIndex.Remove(element);
            return;
        }
        
        T lastElement = _elements[lastIdx];
        
        _elements[idx] = lastElement;
        _elements.RemoveAt(lastIdx);
        
        _elementToIndex[lastElement] = idx;
        _elementToIndex.Remove(element);
    }

    public IEnumerator<T> GetEnumerator() => _elements.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public static class EnumerableExtensions
{
    public static IndexedSet<T> ToIndexedSet<T>(this IEnumerable<T> source) where T : class
    {
        return new IndexedSet<T>(source);
    }
}