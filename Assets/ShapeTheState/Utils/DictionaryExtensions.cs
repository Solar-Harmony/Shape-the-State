using System.Collections.Generic;

namespace ShapeTheState.Utils
{
    public static class DictionaryExtensions
    {
        public static void MultimapAdd<TKey, TCollection, TValue>(
            this Dictionary<TKey, TCollection> dict, 
            TKey key, 
            TValue value
        ) where TCollection : ICollection<TValue>, new()
        {
            if (dict.ContainsKey(key))
            {
                dict[key].Add(value);
            }
            else
            {
                dict.Add(key, [value]);
            }
        }
    }
}