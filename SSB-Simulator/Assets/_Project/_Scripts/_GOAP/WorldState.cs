using System.Collections.Generic;

namespace GOAP
{
    public class WorldState
    {
        private Dictionary<string, object> _facts = new();
        public void Set(string key, object value) => _facts[key] = value;
        public T Get<T>(string key) => _facts.TryGetValue(key, out var val) ? (T)val : default;

        public bool GetBool(string key) => Get<bool>(key);
        public float GetFloat(string key) => Get<float>(key);

        public WorldState Clone()
        {
            var clone = new WorldState();
            foreach (var kvp in _facts)
            {
                clone._facts[kvp.Key] = kvp.Value;
            }

            return clone;
        }

        public bool MeetsConditions(Dictionary<string, bool> conditions)
        {
            foreach (var condition in conditions)
            {
                if (GetBool(condition.Key) != condition.Value)
                    return false;
            }
            return true;
        }
    }
}