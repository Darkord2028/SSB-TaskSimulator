using UnityEngine;

namespace SSB
{
    public class PlacementSpot : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private ItemType acceptedItem;
        [SerializeField] private bool isCorrectPlacement = true;
        [SerializeField] private float activationRadius = 3f;

        [Header("Dependencies")]
        [Tooltip("Other spots that must be filled BEFORE this spot becomes available")]
        [SerializeField] private PlacementSpot[] requiredSpots;

        [Header("Visuals")]
        [SerializeField] private MeshRenderer ghostMesh;
        [SerializeField] private Material ghostMaterial;
        [SerializeField] private Material invalidMaterial;

        public bool IsFilled { get; private set; }
        public bool IsCorrect => isCorrectPlacement;
        public ItemType AcceptedItem => acceptedItem;

        private PickupItem _placedItem;

        private void Start()
        {
            ghostMesh.enabled = false;
        }

        /// Call this every frame from the player holding an item
        public bool TryShowGhost(ItemType heldItem, Vector3 playerPosition)
        {
            if (IsFilled) return false;

            float dist = Vector3.Distance(transform.position, playerPosition);
            if (dist > activationRadius)
            {
                ghostMesh.enabled = false;
                return false;
            }

            // Wrong item type
            if (heldItem != acceptedItem)
            {
                ghostMesh.enabled = false;
                return false;
            }

            // Check dependencies
            if (!AreDependenciesMet())
            {
                ghostMesh.enabled = false;
                return false;
            }

            // Show ghost
            ghostMesh.enabled = true;
            ghostMesh.material = isCorrectPlacement ? ghostMaterial : ghostMaterial; // same ghost for both — player doesn't know
            return true;
        }

        public void HideGhost()
        {
            if (!IsFilled)
                ghostMesh.enabled = false;
        }

        public void PlaceItem(PickupItem item)
        {
            IsFilled = true;
            _placedItem = item;

            item.transform.SetParent(transform);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
            item.OnPlaced();

            // Replace ghost with actual item visuals
            ghostMesh.enabled = false;
        }

        public PickupItem RemoveItem()
        {
            if (!IsFilled) return null;

            var item = _placedItem;
            _placedItem = null;
            IsFilled = false;

            item.transform.SetParent(null);
            item.OnRemoved();
            return item;
        }

        private bool AreDependenciesMet()
        {
            foreach (var dep in requiredSpots)
            {
                if (dep != null && !dep.IsFilled)
                    return false;
            }
            return true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsFilled ? Color.green : (isCorrectPlacement ? Color.yellow : Color.red);
            Gizmos.DrawWireSphere(transform.position, 0.3f);

            // Draw dependency lines
            if (requiredSpots != null)
            {
                Gizmos.color = Color.cyan;
                foreach (var dep in requiredSpots)
                {
                    if (dep != null)
                        Gizmos.DrawLine(transform.position, dep.transform.position);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.15f);
            Gizmos.DrawWireSphere(transform.position, activationRadius);
        }
    }
}