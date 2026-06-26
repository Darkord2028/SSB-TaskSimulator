using UnityEngine;

namespace SSB
{
    public class ItemInteraction : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private float pickupRadius = 2.5f;
        [SerializeField] private Transform holdPoint;

        public PickupItem HeldItem { get; private set; }
        public bool HasItem => HeldItem != null;

        private PickupItem _nearestItem;
        private PlacementSpot _nearestSpot;
        private PlacementSpot[] _allSpots;

        private void Start()
        {
            _allSpots = FindObjectsByType<PlacementSpot>(FindObjectsSortMode.None);
        }

        private void Update()
        {
            if (HasItem)
                UpdatePlacementCheck();
            else
                UpdatePickupCheck();
        }

        // --- PICKUP SCAN ---

        private void UpdatePickupCheck()
        {
            // Un-outline previous
            if (_nearestItem != null)
                _nearestItem.ShowOutline(false);

            _nearestItem = FindNearestItem();

            if (_nearestItem != null)
                _nearestItem.ShowOutline(true);
        }

        private PickupItem FindNearestItem()
        {
            PickupItem best = null;
            float bestDist = pickupRadius;

            var items = FindObjectsByType<PickupItem>(FindObjectsSortMode.None);
            foreach (var item in items)
            {
                if (!item.IsAvailable) continue;
                float d = Vector3.Distance(transform.position, item.transform.position);
                if (d < bestDist) { bestDist = d; best = item; }
            }
            return best;
        }

        // --- PLACEMENT SCAN ---

        private void UpdatePlacementCheck()
        {
            // Hide previous ghost
            if (_nearestSpot != null)
                _nearestSpot.HideGhost();

            _nearestSpot = null;
            float bestDist = float.MaxValue;

            foreach (var spot in _allSpots)
            {
                if (spot.TryShowGhost(HeldItem.ItemType, transform.position))
                {
                    float d = Vector3.Distance(transform.position, spot.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        _nearestSpot = spot;
                    }
                }
            }
        }

        // --- ACTIONS (called from BotController input) ---

        public bool TryPickup()
        {
            if (HasItem || _nearestItem == null) return false;

            HeldItem = _nearestItem;
            HeldItem.PickUp(holdPoint);
            _nearestItem = null;
            return true;
        }

        public bool TryPlace()
        {
            if (!HasItem || _nearestSpot == null) return false;

            _nearestSpot.PlaceItem(HeldItem);
            HeldItem = null;
            _nearestSpot = null;
            return true;
        }

        public void DropItem()
        {
            if (!HasItem) return;

            Vector3 dropPos = transform.position + transform.forward * 1f;
            HeldItem.Drop(dropPos);
            HeldItem = null;
        }

        /// Returns true if a valid placement spot is nearby
        public bool CanPlace() => _nearestSpot != null;

        /// Returns true if a pickable item is nearby
        public bool CanPickup() => _nearestItem != null;

        // Clean up outlines when bot is unpossessed
        public void ClearHighlights()
        {
            if (_nearestItem != null)
            {
                _nearestItem.ShowOutline(false);
                _nearestItem = null;
            }
            if (_nearestSpot != null)
            {
                _nearestSpot.HideGhost();
                _nearestSpot = null;
            }
        }
    }
}