using System.Collections.Generic;
using UnityEngine;

namespace GOAP
{
    public class Blackboard
    {
        private Dictionary<string, object> _data = new();

        public void Set<T>(string key, T value) => _data[key] = value;

        public T Get<T>(string key) => _data.TryGetValue(key, out var val) ? (T)val : default;

        public bool Has(string key) => _data.ContainsKey(key);

        public void Clear() => _data.Clear();
    }
}