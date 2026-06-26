using UnityEngine;

namespace SSB
{
    public enum ItemType { Plank, WoodenPole, Rope, Load }

    public class PickupItem : MonoBehaviour
    {
        [SerializeField] private ItemType itemType;
        [SerializeField] private Outline outline; // Unity outline component or custom

        public ItemType ItemType => itemType;
        public bool IsPickedUp { get; private set; }
        public bool IsPlaced { get; private set; }
        public bool IsAvailable => !IsPickedUp && !IsPlaced;

        private Collider _collider;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            if (outline != null) outline.enabled = false;
        }

        public void ShowOutline(bool show)
        {
            if (outline != null) outline.enabled = show;
        }

        public void PickUp(Transform holdPoint)
        {
            IsPickedUp = true;
            ShowOutline(false);

            if (_collider != null) _collider.enabled = false;

            transform.SetParent(holdPoint);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void Drop(Vector3 position)
        {
            IsPickedUp = false;

            transform.SetParent(null);
            transform.position = position;

            if (_collider != null) _collider.enabled = true;
        }

        public void OnPlaced()
        {
            IsPickedUp = false;
            IsPlaced = true;
            if (_collider != null) _collider.enabled = true;
        }

        public void OnRemoved()
        {
            IsPlaced = false;
        }
    }
}