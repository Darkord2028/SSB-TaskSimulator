using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SSB
{
    public class LevelResultReporter : MonoBehaviour
    {
        [Header("Level Identification")]
        [SerializeField] private int world;
        [SerializeField] private int level;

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

        // --- CATALOGUE CACHE ---
        private const string BASE_URL = "https://gameapi.veerashrayaacademy.com/api/v1";
        private static CatalogueResponse _cachedCatalogue; // Static ensures it only downloads once per session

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
            Debug.Log("[LevelResultReporter] Level failed. No data sent to API.");
        }

        private async void ReportLevelCompletion(float completionTimeSeconds, int hintsUsed)
        {
            _reported = true;

            // 1. Commit progress to local disk
            SaveManager.Instance.CompleteLevel(world, level, completionTimeSeconds, hintsUsed);

            // 2. Ensure Catalogue is downloaded to map the UUID
            await EnsureCatalogueLoaded();

            string categoryCode = GetWorldCategoryCode();
            string levelId = GetLevelUUID(categoryCode, level);

            // Abort upload if mapping fails (prevents 422 errors)
            if (string.IsNullOrEmpty(levelId))
            {
                Debug.LogWarning($"[LevelResultReporter] Run saved locally, but not uploaded. Could not find UUID for {categoryCode} Level {level}.");
                return;
            }

            // 3. Format Data for the Backend API
            int durationMs = Mathf.RoundToInt(completionTimeSeconds * 1000f);
            string uniqueClientRef = System.Guid.NewGuid().ToString();

            // 4. Send to Server via AuthManager
            if (AuthManager.Instance != null && !string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
            {
                Debug.Log($"[LevelResultReporter] Submitting Run: {categoryCode}-{level} ({levelId}) in {durationMs}ms...");
                bool success = await AuthManager.Instance.SubmitLevelRun(levelId, durationMs, uniqueClientRef);

                if (success)
                {
                    Debug.Log("[LevelResultReporter] Successfully posted to the live leaderboard!");
                }
            }
            else
            {
                Debug.LogWarning("[LevelResultReporter] Not logged in! Run was saved locally but could not be sent to the leaderboard.");
            }
        }

        // --- CATALOGUE FETCHING & MAPPING METHODS ---

        private async Task<bool> EnsureCatalogueLoaded()
        {
            // If we already downloaded it this session, skip the network request
            if (_cachedCatalogue != null) return true;

            if (AuthManager.Instance == null || string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
            {
                Debug.LogWarning("[LevelResultReporter] Cannot fetch catalogue to map UUIDs: Not logged in.");
                return false;
            }

            using (UnityWebRequest request = new UnityWebRequest($"{BASE_URL}/catalogue", "GET"))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Accept", "application/json");
                request.SetRequestHeader("Authorization", $"Bearer {AuthManager.Instance.CurrentBearerToken}");

                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();

                if (request.responseCode == 200)
                {
                    _cachedCatalogue = JsonUtility.FromJson<CatalogueResponse>(request.downloadHandler.text);
                    Debug.Log("[LevelResultReporter] Catalogue successfully downloaded and cached in memory.");
                    return true;
                }

                Debug.LogError($"[LevelResultReporter] Failed to fetch catalogue to map UUIDs: {request.responseCode}");
                return false;
            }
        }

        private string GetLevelUUID(string categoryCode, int levelNumber)
        {
            if (_cachedCatalogue == null || _cachedCatalogue.categories == null) return null;

            foreach (var cat in _cachedCatalogue.categories)
            {
                if (cat.code != categoryCode) continue;

                foreach (var diff in cat.difficulties)
                {
                    foreach (var lvl in diff.levels)
                    {
                        if (lvl.number == levelNumber)
                        {
                            return lvl.id;
                        }
                    }
                }
            }
            return null;
        }

        // --- UI & PROGRESSION METHODS ---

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

        // --- JSON SERIALIZATION STRUCTS ---

        [Serializable]
        public class CatalogueResponse
        {
            public bool can_play_paid_levels;
            public CatalogueCategory[] categories;
        }

        [Serializable]
        public class CatalogueCategory
        {
            public string code;
            public CatalogueDifficulty[] difficulties;
        }

        [Serializable]
        public class CatalogueDifficulty
        {
            public string difficulty;
            public CatalogueLevel[] levels;
        }

        [Serializable]
        public class CatalogueLevel
        {
            public string id;
            public int number;
            public bool is_free;
            public bool locked;
            public bool completed;
            public int best_duration_ms;
        }
    }
}