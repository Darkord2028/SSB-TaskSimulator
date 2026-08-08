using UnityEngine;
using UnityEngine.Events;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;

namespace SSB
{
    [Serializable]
    public class StructureRoute
    {
        public string RouteName;
        [Tooltip("The correct points required to solve this structure.")]
        public List<ItemPlacePoint> RouteDropPoints;

        [Tooltip("Fake/Wrong points that activate to confuse the player.")]
        public List<ItemPlacePoint> DecoyDropPoints;

        [Header("Route Events")]
        public UnityEvent OnRouteActivated;
        public UnityEvent OnRouteCompleted;

        public bool IsCompleted { get; set; }
    }

    public class LevelGoal : MonoBehaviour
    {
        private int botsRequired = 5;
        private int totalTime = 300;

        [Tooltip("Leave this EMPTY if using Multi-Route structures below.")]
        [SerializeField] private List<ItemPlacePoint> requiredItemDropPoints;

        [Header("Multi-Route Mechanics")]
        [Tooltip("Wait this many seconds after bot enters ring before resetting.")]
        [SerializeField] private float routeCompletionDelay = 2.0f;
        [SerializeField] private List<StructureRoute> structureRoutes;

        [Header("References")]
        [SerializeField] private List<ItemPlacePoint> allItemDropPoints;

        [Header("Timer UI Feedback")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Color penaltyColor = Color.red;
        [SerializeField] private float penaltyScaleMultiplier = 1.3f;
        [SerializeField] private float penaltyAnimationDuration = 0.4f;

        [Header("Events")]
        public UnityEvent OnLevelComplete;
        public UnityEvent OnLevelLost;
        public UnityEvent OnRouteSelectionRequired;

        public float CurrentTime => _currentTime;

        private HashSet<BotController> _botsInZone = new HashSet<BotController>();
        private bool isTimerPaused = true;
        private bool _isLevelComplete;
        private bool _isLevelLost;
        private bool _isCompletingRoute;
        private float _currentTime;
        private int _activeRouteIndex = -1;

        // UI Animation Cache
        private Coroutine _penaltyCoroutine;
        private Coroutine _deductTextCoroutine;
        private TMP_Text _timerDeductText;
        private Color _originalColor;
        private Vector3 _originalScale = Vector3.one;

        [Header("Debug")]
        [SerializeField] private int BotsFinished;
        [SerializeField] private string ActiveRouteName = "None";

        #region Unity Callbacks

        private void Start()
        {
            _currentTime = totalTime;

            if (timerText != null)
            {
                CacheTimerTextDefaults(timerText);
            }

            foreach (var point in requiredItemDropPoints)
            {
                if (point != null) point.OnStateChanged += CheckWinCondition;
            }

            if (structureRoutes != null && structureRoutes.Count > 0)
            {
                foreach (var route in structureRoutes)
                {
                    foreach (var point in route.RouteDropPoints)
                        if (point != null) point.OnStateChanged += CheckWinCondition;
                }

                EnableTimer(false);
                OnRouteSelectionRequired?.Invoke();
            }
            else
            {
                EnableTimer(true);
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
                if (point != null) point.OnStateChanged -= CheckWinCondition;
            }

            if (structureRoutes != null)
            {
                foreach (var route in structureRoutes)
                {
                    foreach (var point in route.RouteDropPoints)
                        if (point != null) point.OnStateChanged -= CheckWinCondition;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            BotController bot = other.GetComponent<BotController>();
            if (bot != null && !_botsInZone.Contains(bot))
            {
                _botsInZone.Add(bot);
                BotsFinished = _botsInZone.Count;
                CheckWinCondition();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            BotController bot = other.GetComponent<BotController>();
            if (bot != null && _botsInZone.Contains(bot))
            {
                _botsInZone.Remove(bot);
                BotsFinished = _botsInZone.Count;
            }
        }

        #endregion

        #region Multi-Route Logic

        public void SelectRoute(int index)
        {
            if (index < 0 || index >= structureRoutes.Count) return;

            _activeRouteIndex = index;
            var activeRoute = structureRoutes[_activeRouteIndex];
            ActiveRouteName = activeRoute.RouteName;

            for (int i = 0; i < structureRoutes.Count; i++)
            {
                bool isThisRouteActive = (i == _activeRouteIndex);

                foreach (var point in structureRoutes[i].RouteDropPoints)
                {
                    if (point != null) point.gameObject.SetActive(isThisRouteActive);
                }

                foreach (var point in structureRoutes[i].DecoyDropPoints)
                {
                    if (point != null) point.gameObject.SetActive(isThisRouteActive);
                }
            }

            EnableTimer(true);
            activeRoute.OnRouteActivated?.Invoke();
        }

        public List<StructureRoute> GetAvailableRoutes()
        {
            return structureRoutes;
        }

        #endregion

        #region Win/Lose Logic

        private void CheckWinCondition()
        {
            if (_isLevelComplete || _isCompletingRoute) return;

            if (structureRoutes != null && structureRoutes.Count > 0)
            {
                if (_activeRouteIndex < 0 || _activeRouteIndex >= structureRoutes.Count) return;

                var activeRoute = structureRoutes[_activeRouteIndex];
                if (activeRoute.IsCompleted) return;

                bool allItemsPlaced = activeRoute.RouteDropPoints.Where(p => p != null).All(p => p.IsOccupied);
                if (!allItemsPlaced) return;

                if (_botsInZone.Count < 1) return;

                StartCoroutine(CompleteRouteSequence(activeRoute));
            }
            else
            {
                if (_botsInZone.Count < botsRequired) return;

                bool allItemsPlaced = requiredItemDropPoints.Where(p => p != null).All(p => p.IsOccupied);
                if (!allItemsPlaced) return;

                TriggerLevelComplete();
            }
        }

        private IEnumerator CompleteRouteSequence(StructureRoute activeRoute)
        {
            _isCompletingRoute = true;

            EnableTimer(false);

            yield return new WaitForSeconds(routeCompletionDelay);

            activeRoute.IsCompleted = true;

            foreach (var point in activeRoute.RouteDropPoints)
            {
                if (point != null) point.enabled = false;
            }
            foreach (var point in activeRoute.DecoyDropPoints)
            {
                if (point != null) point.gameObject.SetActive(false);
            }

            activeRoute.OnRouteCompleted?.Invoke();

            if (structureRoutes.All(r => r.IsCompleted))
            {
                TriggerLevelComplete();
            }
            else
            {
                _activeRouteIndex = -1;
                ActiveRouteName = "Choosing...";

                ResetWorldState();

                OnRouteSelectionRequired?.Invoke();
            }

            _isCompletingRoute = false;
        }

        private void ResetWorldState()
        {
            _botsInZone.Clear();
            BotsFinished = 0;

            if (GameContext.Instance != null && GameContext.Instance.BotManager != null)
            {
                GameContext.Instance.BotManager.ResetBotsToSpawn();
            }

            if (allItemDropPoints != null)
            {
                foreach (var point in allItemDropPoints)
                {
                    if (point != null) point.Vacate();
                }
            }

            ItemBase[] allItems = FindObjectsByType<ItemBase>(FindObjectsSortMode.None);
            foreach (var item in allItems)
            {
                if (item != null) item.ResetToStart();
            }
        }

        private void TriggerLevelComplete()
        {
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

        public void SetTotalTime(int time)
        {
            totalTime = time;
        }

        public void SetTotalBotRequired(int count)
        {
            botsRequired = count;
        }

        public string GetFormattedTime()
        {
            int minutes = Mathf.FloorToInt(_currentTime / 60);
            int seconds = Mathf.FloorToInt(_currentTime % 60);
            return string.Format("{0:00}:{1:00}", minutes, seconds);
        }

        public void SetTimerText(TMP_Text text)
        {
            timerText = text;
            if (timerText != null)
            {
                CacheTimerTextDefaults(timerText);
            }
        }

        public void SetTimerDeductText(TMP_Text text)
        {
            _timerDeductText = text;
            if (_timerDeductText != null)
            {
                _timerDeductText.transform.parent.gameObject.SetActive(false);
            }
        }

        public void DeductTime(float seconds)
        {
            _currentTime -= seconds;
            if (_currentTime <= 0)
            {
                _currentTime = 0;
                TriggerLevelLost();
            }

            if (gameObject.activeInHierarchy)
            {
                // Trigger Text Shake/Color Animation
                if (timerText != null)
                {
                    if (_penaltyCoroutine != null) StopCoroutine(_penaltyCoroutine);
                    _penaltyCoroutine = StartCoroutine(AnimateTimerPenalty());
                }

                // Trigger Deduct Panel Popup
                if (_timerDeductText != null)
                {
                    if (_deductTextCoroutine != null) StopCoroutine(_deductTextCoroutine);
                    _deductTextCoroutine = StartCoroutine(ShowTimerDeductRoutine(seconds));
                }
            }
        }

        public void SetLevelReporterToItem(LevelResultReporter levelReporter)
        {
            foreach (ItemPlacePoint point in allItemDropPoints)
            {
                point.SetLevelReporter(levelReporter);
            }
        }

        public List<ItemPlacePoint> GetUnsolvedPoints()
        {
            List<ItemPlacePoint> points = new List<ItemPlacePoint>();

            foreach (ItemPlacePoint point in allItemDropPoints)
            {
                if (point == null || !point.gameObject.activeInHierarchy) continue;

                if (point.IsCorrectPlacement && !point.IsOccupied && !point.IsEndGoal && !point.IsSolved)
                {
                    List<ItemPlacePoint> preReq = point.RequiredFilledPoints;

                    foreach (ItemPlacePoint pre in preReq) { points.Add(pre); }
                    points.Add(point);
                    return points;
                }
            }

            return points;
        }

        public void EnableTimer(bool enable)
        {
            isTimerPaused = !enable;
        }

        #endregion

        #region UI Animation

        private void CacheTimerTextDefaults(TMP_Text text)
        {
            _originalColor = text.color;
            _originalScale = text.transform.localScale;
            penaltyColor.a = 1f;
            if (_originalColor.a == 0f) _originalColor.a = 1f;
        }

        private IEnumerator AnimateTimerPenalty()
        {
            float elapsed = 0f;
            Vector3 targetScale = _originalScale * penaltyScaleMultiplier;

            timerText.color = penaltyColor;
            timerText.transform.localScale = targetScale;

            while (elapsed < penaltyAnimationDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / penaltyAnimationDuration;
                t = t * t * (3f - 2f * t); // ease in out

                timerText.color = Color.Lerp(penaltyColor, _originalColor, t);
                timerText.transform.localScale = Vector3.Lerp(targetScale, _originalScale, t);
                yield return null;
            }

            timerText.color = _originalColor;
            timerText.transform.localScale = _originalScale;
            _penaltyCoroutine = null;
        }

        private IEnumerator ShowTimerDeductRoutine(float penaltyAmount)
        {
            if (_timerDeductText == null) yield break;

            _timerDeductText.text = $"-{penaltyAmount}";
            GameObject deductPanel = _timerDeductText.transform.parent.gameObject;
            deductPanel.SetActive(true);

            yield return new WaitForSeconds(1.5f);

            deductPanel.SetActive(false);
            _deductTextCoroutine = null;
        }

        #endregion
    }
}