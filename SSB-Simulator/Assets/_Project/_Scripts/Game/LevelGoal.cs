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
        [SerializeField] private List<ItemPlacePoint> requiredItemDropPoints;

        [Header("Hint")]
        [SerializeField] private List<ItemPlacePoint> allPlacedItems;
        [SerializeField] private float hintShowTime = 2.0f;
        [SerializeField] private int hintTimePenalty = 300;

        [Header("Events")]
        public UnityEvent OnLevelComplete;
        public UnityEvent OnLevelLost;

        public float CurrentTime => _currentTime;

        private int botsRequired;
        private HashSet<BotController> _botsInZone = new HashSet<BotController>();
        private bool _isLevelComplete;
        private bool _isLevelLost;
        private bool _isHintTaken;

        private float _currentTime;

        private CountdownTimer _hintTimer;

        [Header("Debug")]
        [SerializeField] private int BotsFinished;

        #region Unity Callbacks

        private void Start()
        {
            _currentTime = totalTime;
            botsRequired = GameContext.Instance.BotManager.BotCount;

            foreach (var point in requiredItemDropPoints)
            {
                if (point != null)
                    point.OnStateChanged += CheckWinCondition;
            }
        }

        private void Update()
        {
            _hintTimer.Tick(Time.deltaTime);
            if (_hintTimer.JustFinished)
            {
                foreach (ItemPlacePoint item in allPlacedItems)
                {
                    item.SetHintHighlight(false);
                    item.enabled = true;
                }
            }

            if (!_isLevelComplete || !_isLevelLost)
            {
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
                BotsFinished = _botsInZone.Count();
                CheckWinCondition();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            BotController bot = other.GetComponent<BotController>();
            if (bot != null)
                _botsInZone.Remove(bot);
                BotsFinished = _botsInZone.Count();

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

        public void ShowHint()
        {
            if (_isLevelComplete || _isLevelLost) return;

            foreach (ItemPlacePoint item in allPlacedItems)
            {
                if (item == null || item.IsEndGoal || !item.IsCorrectPlacement) continue;
                item.SetHintHighlight(true);
                item.enabled = false;
            }

            _hintTimer.Start(hintShowTime);

            if (!_isHintTaken)
            {
                _isHintTaken = true;
                _currentTime -= hintTimePenalty;
            }
        }

        #endregion
    }
}