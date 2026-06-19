using System.Collections.Generic;
using UnityEngine;

namespace GOAP
{
    public static class ItemRegistry
    {
        private static readonly List<ItemBase> _items = new();

        public static void Register(ItemBase item) => _items.Add(item);
        public static void Unregister(ItemBase item) => _items.Remove(item);

        public static int Count() => _items.Count;
        
        public static ItemBase GetNearest(Vector3 position)
        {
            ItemBase nearest = null;
            float minDist = float.MaxValue;
            foreach (var item in _items)
            {
                float d = Vector3.Distance(position, item.transform.position);
                if (d < minDist) { minDist = d; nearest = item; }
            }
            return nearest;
        }
    }
}