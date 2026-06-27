using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using System.Linq;

namespace SSB
{
    public class LevelGoal : MonoBehaviour
    {
        [Header("Win Conditions")]
        [SerializeField] private int botsRequired = 4;
        [SerializeField] private List<ItemPlacePoint> requiredItemDropPoints;

        [Header("Events")]
        public UnityEvent OnLevelComplete;

        private HashSet<BotController> _botsInZone = new HashSet<BotController>();
        private bool _isLevelComplete = false;

        private void Start()
        {
            foreach (var point in requiredItemDropPoints)
            {
                if (point != null)
                    point.OnStateChanged += CheckWinCondition;
            }
        }

        private void OnDestroy()
        {
            foreach (var point in requiredItemDropPoints)
            {
                if (point != null)
                    point.OnStateChanged -= CheckWinCondition;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            BotController bot = other.GetComponent<BotController>();
            if (bot != null && !_botsInZone.Contains(bot))
            {
                _botsInZone.Add(bot);
                CheckWinCondition();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            BotController bot = other.GetComponent<BotController>();
            if (bot != null && _botsInZone.Contains(bot))
            {
                _botsInZone.Remove(bot);
            }
        }

        private void CheckWinCondition()
        {
            if (_isLevelComplete) return;

            if (_botsInZone.Count < botsRequired) return;

            bool allItemsPlaced = requiredItemDropPoints.All(point => point.IsOccupied);
            if (!allItemsPlaced) return;

            _isLevelComplete = true;
            OnLevelComplete?.Invoke();

            foreach(ItemPlacePoint item in requiredItemDropPoints)
            {
                item.enabled = false;
            }

            Debug.Log("LEVEL COMPLETE: All bots and helping materials have crossed the finish line!");
        }
    }
}