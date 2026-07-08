using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using System.Linq;

namespace SSB
{
    public class LevelGoal : MonoBehaviour
    {
        [Header("Win Conditions")]
        [SerializeField] private int botsRequired;
        [SerializeField] private int totalTime = 900;
        [SerializeField] private List<ItemPlacePoint> requiredItemDropPoints;

        [Header("References")]
        [SerializeField] private List<ItemPlacePoint> allItemDropPoints;

        [Header("Events")]
        public UnityEvent OnLevelComplete;
        public UnityEvent OnLevelLost;

        public float CurrentTime => _currentTime;

        private HashSet<BotController> _botsInZone = new HashSet<BotController>();
        private bool isTimerPaused = true;
        private bool _isLevelComplete;
        private bool _isLevelLost;
        private float _currentTime;

        [Header("Debug")]
        [SerializeField] private int BotsFinished;

        #region Unity Callbacks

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

            if (_currentTime > 0 && !isTimerPaused)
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
            if (bot != null)
            {
                _botsInZone.Add(bot);
                BotsFinished = _botsInZone.Count;
                CheckWinCondition();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            BotController bot = other.GetComponent<BotController>();
            if (bot != null)
            {
                _botsInZone.Remove(bot);
                BotsFinished = _botsInZone.Count;
            }
        }

        #endregion

        #region Win/Lose Logic

        private void CheckWinCondition()
        {
            if (_isLevelComplete) return;
            if (_botsInZone.Count < botsRequired) return;

            bool allItemsPlaced = requiredItemDropPoints.All(p => p != null && p.IsOccupied);
            if (!allItemsPlaced) return;

            _isLevelComplete = true;
            OnLevelComplete?.Invoke();

            foreach (ItemPlacePoint item in requiredItemDropPoints)
            {
                if (item != null) item.enabled = false;
            }
        }

        private void TriggerLevelLost()
        {
            _isLevelLost = true;
            OnLevelLost?.Invoke();
        }

        #endregion

        #region Public API

        public string GetFormattedTime()
        {
            int minutes = Mathf.FloorToInt(_currentTime / 60);
            int seconds = Mathf.FloorToInt(_currentTime % 60);
            return string.Format("{0:00}:{1:00}", minutes, seconds);
        }

        public void DeductTime(float seconds)
        {
            _currentTime -= seconds;
            if (_currentTime <= 0)
            {
                _currentTime = 0;
                TriggerLevelLost();
            }
        }

        public List<ItemPlacePoint> GetUnsolvedPoints()
        {
            List<ItemPlacePoint> points = new List<ItemPlacePoint>();
            foreach (ItemPlacePoint itemPoint in allItemDropPoints)
            {
                if (itemPoint.IsCorrectPlacement && !itemPoint.IsOccupied)
                {
                    points.Add(itemPoint);
                }
            }

            return points;
        }

        public void EnableTimer(bool enable)
        {
            isTimerPaused = !enable;
        }

        #endregion
    }
}