using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

namespace SSB
{
    [RequireComponent(typeof(Collider))]
    public class ItemWeightDetector : MonoBehaviour
    {
        [Header("Configuration")]
        [Tooltip("Reference to the main ItemBase. Auto-finds if left empty.")]
        [SerializeField] private ItemBase parentItem;

        [Tooltip("Maximum number of bots allowed on this item before triggering a penalty.")]
        [SerializeField] private int maxBotsAllowed = 1;

        [Header("Events")]
        public UnityEvent OnOverloaded;

        // Tracks exactly who is currently standing on the item
        private HashSet<BotController> _botsOnItem = new HashSet<BotController>();

        private void Awake()
        {
            // Auto-fetch the ItemBase from the parent if not assigned in Inspector
            if (parentItem == null)
                parentItem = GetComponentInParent<ItemBase>();

            // Failsafe: Ensure the collider on this object is actually set to Trigger
            Collider col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Do not detect weight if the item is currently being carried in someone's hands
            if (parentItem != null && parentItem.IsHeld) return;

            BotController bot = other.GetComponent<BotController>();
            if (bot != null && !_botsOnItem.Contains(bot))
            {
                _botsOnItem.Add(bot);
                CheckLoadLimit();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            BotController bot = other.GetComponent<BotController>();
            if (bot != null && _botsOnItem.Contains(bot))
            {
                _botsOnItem.Remove(bot);
            }
        }

        private void Update()
        {
            // Failsafe: If the item gets picked up while someone was standing on it, clear the list
            if (parentItem != null && parentItem.IsHeld && _botsOnItem.Count > 0)
            {
                _botsOnItem.Clear();
            }
        }

        private void CheckLoadLimit()
        {
            if (_botsOnItem.Count > maxBotsAllowed)
            {
                string itemName = parentItem != null ? parentItem.gameObject.name : gameObject.name;
                Debug.LogWarning($"[RULE VIOLATION] {itemName} is overloaded! {_botsOnItem.Count} bots are on it.");

                OnOverloaded?.Invoke();
            }
        }

        // Optional: Draw a visual box in the editor to easily see the trigger area
        private void OnDrawGizmos()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                Gizmos.color = new Color(1f, 0f, 0f, 0.3f); // Transparent Red
                Gizmos.matrix = transform.localToWorldMatrix;

                if (col is BoxCollider box)
                    Gizmos.DrawCube(box.center, box.size);
            }
        }
    }
}