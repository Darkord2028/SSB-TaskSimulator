using UnityEngine;

namespace GOAP
{
    public abstract class ItemBase : MonoBehaviour, IItem
    {
        public abstract string ItemName { get; }
        public abstract Sprite ItemSprite { get; }
        public abstract void OnPickedUp(GoapAgent agent);
        public abstract void OnDrop(GoapAgent agent);

        private void OnEnable() => ItemRegistry.Register(this);
        private void OnDisable() => ItemRegistry.Unregister(this);

    }
}