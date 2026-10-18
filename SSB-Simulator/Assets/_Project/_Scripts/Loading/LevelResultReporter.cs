using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SSB
{
    public class LevelResultReporter : MonoBehaviour
    {
        [Header("Level Identification")]
        [SerializeField] private int world;
        [SerializeField] private int level;

        [Tooltip("If your backend uses specific UUIDs for levels, paste it here. Otherwise, leave empty to auto-generate (e.g., 'PGT-1').")]
        [SerializeField] private string specificApiLevelId = "";

        [Header("UI")]
        [SerializeField] private TextMeshProUGUI levelShowText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button[] restartLevelButtons;

        [Header("Monetization")]
        [Tooltip("The exact name of the scene to load if the next level is locked.")]
        [SerializeField] private string subscriptionSceneName = "Subscription";

        private BotManager _botManager;
        private LevelGoal _levelGoal;
        private HintSystem _hintSystem;
        private float _startTime;
        private bool _reported;

        private void Awake()
        {
            _botManager = GetComponent<BotManager>();
            _hintSystem = GetComponent<HintSystem>();
        }

        private void Start()
        {
            _levelGoal = _botManager.GetLevelGoal();
            _startTime = Time.time;

            if (levelShowText != null)
            {
                SetLevelText(levelShowText);
            }

            if (_levelGoal != null)
            {
                _levelGoal.OnLevelComplete += OnComplete;
                _levelGoal.OnLevelLost += OnLost;
            }

            if (nextLevelButton != null)
            {
                int maxLevelInWorld = 30;

                if (level >= maxLevelInWorld)
                {
                    nextLevelButton.gameObject.SetActive(false);
                }
                else
                {
                    nextLevelButton.gameObject.SetActive(true);
                    nextLevelButton.onClick.AddListener(LoadNextLevel);
                }
            }

            foreach (Button button in restartLevelButtons)
            {
                if (button != null)
                {
                    button.onClick.AddListener(RestartLevel);
                }
            }
        }

        private void OnDestroy()
        {
            if (_levelGoal != null)
            {
                _levelGoal.OnLevelComplete -= OnComplete;
                _levelGoal.OnLevelLost -= OnLost;
            }
        }

        private void OnComplete()
        {
            if (_reported) return;

            float completionTimeSeconds = Time.time - _startTime;
            int hintsUsed = _hintSystem != null ? _hintSystem.HintsUsed : 0;

            ReportLevelCompletion(completionTimeSeconds, hintsUsed);
        }

        private void OnLost()
        {
            // The Game API only tracks successful completions for the leaderboard.
            // We do not send failed runs to the server, but you can still handle local logic here.
            Debug.Log("[LevelResultReporter] Level failed. No data sent to API.");
        }

        private async void ReportLevelCompletion(float completionTimeSeconds, int hintsUsed)
        {
            _reported = true;

            // 1. Commit progress to local disk (unchanged)
            SaveManager.Instance.CompleteLevel(world, level, completionTimeSeconds, hintsUsed);

            // 2. Format Data for the Backend API
            int durationMs = Mathf.RoundToInt(completionTimeSeconds * 1000f);
            string levelId = GetApiLevelId();
            string uniqueClientRef = System.Guid.NewGuid().ToString(); // Helps backend prevent duplicate submissions

            // 3. Send to Server via AuthManager
            if (AuthManager.Instance != null && !string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
            {
                Debug.Log($"[LevelResultReporter] Submitting Run: {levelId} in {durationMs}ms...");
                bool success = await AuthManager.Instance.SubmitLevelRun(levelId, durationMs, uniqueClientRef);

                if (success)
                {
                    Debug.Log("[LevelResultReporter] Successfully posted to the live leaderboard!");
                }
            }
            else
            {
                Debug.LogWarning("[LevelResultReporter] Not logged in! Run was saved locally but could not be sent to the leaderboard.");
                // NOTE: If you implemented the offline queue in SaveManager, you would push the run to the queue here.
            }
        }

        private string GetApiLevelId()
        {
            // If you pasted a strict UUID from the API Catalogue into the Inspector, use it.
            if (!string.IsNullOrEmpty(specificApiLevelId))
                return specificApiLevelId;

            // Otherwise, combine the world string and level number (e.g., "PGT-1")
            return $"{GetWorldCategoryCode()}-{level}";
        }

        private string GetWorldCategoryCode()
        {
            switch (world)
            {
                case 1: return "PGT";
                case 2: return "HGT";
                case 3: return "CT";
                case 4: return "FGT";
                default: return $"World{world}";
            }
        }

        private void SetLevelText(TextMeshProUGUI TMPro)
        {
            TMPro.text = $"{GetWorldCategoryCode()} - Level {level}";
        }

        private void LoadNextLevel()
        {
            int nextLevel = level + 1;

            bool isProgressionUnlocked = SaveManager.Instance.IsLevelUnlocked(nextLevel);
            bool hasSubscription = SaveManager.Instance.CurrentData.isPremiumSubscribed;

            bool isPremiumLevel = (world > 1 || nextLevel > 2);

            if (isPremiumLevel && !hasSubscription)
            {
                Debug.Log($"[LevelResultReporter] Premium level {world}-{nextLevel} reached. Player not subscribed. Redirecting to paywall.");
                GameContext.Instance.SceneLoader.LoadScene(subscriptionSceneName);
            }
            else if (isProgressionUnlocked)
            {
                Debug.Log($"[LevelResultReporter] Loading Next Level: {world}-{nextLevel}");
                GameContext.Instance.SceneLoader.LoadLevel(world, nextLevel);
            }
            else
            {
                Debug.LogWarning($"[LevelResultReporter] Level {world}-{nextLevel} is locked by gameplay progression.");
            }
        }

        private void RestartLevel()
        {
            GameContext.Instance.SceneLoader.LoadLevel(world, level);
        }

        public int GetLevel() { return level; }
        public int GetWorld() { return world; }
    }
}