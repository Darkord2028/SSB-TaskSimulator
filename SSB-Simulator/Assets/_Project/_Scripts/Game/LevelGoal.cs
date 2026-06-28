using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using System.Linq;

namespace SSB
{
    public class LevelGoal : MonoBehaviour
    {
        [Header("Win Conditions")]
        [SerializeField] private int totalTime = 900;
        [SerializeField] private int botsRequired = 4;
        [SerializeField] private List<ItemPlacePoint> requiredItemDropPoints;

        [Header("Events")]
        public UnityEvent OnLevelComplete;
        public UnityEvent OnLevelLost;

        private HashSet<BotController> _botsInZone = new HashSet<BotController>();
        private bool _isLevelComplete = false;
        private bool _isLevelLost = false;

        private float _currentTime;

        public float CurrentTime => _currentTime;

        private void Start()
        {
            _currentTime = totalTime;

            foreach (var point in requiredItemDropPoints)
            {
                if (point != null)
                    point.OnStateChanged += CheckWinCondition;
            }
        }

        private void Update()
        {
            if (_isLevelComplete || _isLevelLost) return;

            if (_currentTime > 0)
            {
                _currentTime -= Time.deltaTime;

                if (_currentTime <= 0)
                {
                    _currentTime = 0;
                    TriggerLevelLost();
                }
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

        private void TriggerLevelLost()
        {
            _isLevelLost = true;
            OnLevelLost?.Invoke();

            Debug.Log("LEVEL FAILED: Time ran out!");
        }

        public string GetFormattedTime()
        {
            int minutes = Mathf.FloorToInt(_currentTime / 60);
            int seconds = Mathf.FloorToInt(_currentTime % 60);
            return string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }
}