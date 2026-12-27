using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace SSB
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        public GameSaveData CurrentData { get; private set; }

        public event Action<bool> OnSubscriptionStatusChanged;
        public event Action OnCatalogueSynced;

        [Header("Debug Options")]
        [Tooltip("Check this to wipe all save data when the game boots.")]
        [SerializeField] private bool clearSaveOnStart = false;
        public bool unlockAllLevels = false;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, "ssb_save_data.json");
        private const string BASE_URL = "https://gameapi.veerashrayaacademy.com/api/v1";

        private ServerCatalogueResponse _serverCatalogue;

        // Track Store IAP and Backend/LMS entitlements independently so they never overwrite each other
        private bool _hasStoreSubscription;
        private bool _hasBackendAccess;
        private bool _hasReceivedStoreStatus;
        private bool _hasReceivedBackendStatus;

        private bool _subscribedToAuth;
        private bool _isSyncingCatalogue;

        /// <summary>
        /// True if the player has an active Google/Apple IAP subscription OR active LMS/backend access.
        /// Falls back to the cached save flag only before either source has synced in this session.
        /// </summary>
        public bool HasActivePremiumAccess
        {
            get
            {
                if (_hasStoreSubscription || _hasBackendAccess)
                    return true;

                if (!_hasReceivedStoreStatus && !_hasReceivedBackendStatus)
                    return CurrentData != null && CurrentData.isPremiumSubscribed;

                return false;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent != null) transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            if (clearSaveOnStart)
            {
                DeleteSaveData();
                clearSaveOnStart = false;
            }

            LoadGame();
        }

        private void OnEnable()
        {
            TrySubscribeAuthEvents();
        }

        private void Start()
        {
            // Retry in Start in case SaveManager woke up before AuthManager
            TrySubscribeAuthEvents();

            if (AuthManager.Instance != null && AuthManager.Instance.CurrentAccess != null)
            {
                SetBackendAccessStatus(AuthManager.Instance.CurrentAccess.can_play_paid_levels);
            }
        }

        private void OnDisable()
        {
            if (_subscribedToAuth && AuthManager.Instance != null)
            {
                AuthManager.Instance.OnAccessRefreshed -= HandleAccessRefreshed;
                AuthManager.Instance.OnSessionExpired -= HandleSessionExpired;
            }
            _subscribedToAuth = false;
        }

        private void TrySubscribeAuthEvents()
        {
            if (_subscribedToAuth || AuthManager.Instance == null) return;

            AuthManager.Instance.OnAccessRefreshed += HandleAccessRefreshed;
            AuthManager.Instance.OnSessionExpired += HandleSessionExpired;
            _subscribedToAuth = true;
        }

        private async void HandleAccessRefreshed(AuthManager.PlayerAccessData access)
        {
            if (access != null)
            {
                SetBackendAccessStatus(access.can_play_paid_levels);
            }

            // Only re-fetch /catalogue here; do NOT call GetMyAccess() again or it will re-trigger OnAccessRefreshed in a loop
            await SyncCatalogueOnlyAsync();
        }

        private void HandleSessionExpired()
        {
            ProfilePictureCache.ClearCache();
            DeleteSaveData();

            GameContext.Instance.SceneLoader.LoadScene("AuthScene");
        }

        public void SaveGame()
        {
            try
            {
                string json = JsonUtility.ToJson(CurrentData, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save data: {ex.Message}");
            }
        }

        public void LoadGame()
        {
            if (File.Exists(SaveFilePath))
            {
                try
                {
                    string json = File.ReadAllText(SaveFilePath);
                    CurrentData = JsonUtility.FromJson<GameSaveData>(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveManager] Corrupt save file, resetting: {ex.Message}");
                    CreateNewSave();
                }
            }
            else
            {
                CreateNewSave();
            }

            SyncWithGameContext();
        }

        private void CreateNewSave()
        {
            Debug.Log("[SaveManager] CREATING new save data.");
            CurrentData = new GameSaveData();
            SaveGame();
        }

        public void DeleteSaveData()
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
                Debug.Log($"[SaveManager] Existing save data DELETED at path: {SaveFilePath}");
            }
            else
            {
                Debug.Log("[SaveManager] No save data found to delete.");
            }

            _serverCatalogue = null;
            _hasBackendAccess = false;
            _hasReceivedBackendStatus = false;
            CurrentData = new GameSaveData();
            RecalculateSubscriptionStatus();
        }

        public void SyncWithGameContext()
        {
            if (GameContext.Instance != null && CurrentData != null)
            {
                GameContext.Instance.SelectedMale(CurrentData.profile.gender == PlayerGender.Male);
            }
        }

        // ==============================================================================
        // BACKEND SYNCHRONIZATION
        // Call this right after AuthManager successfully logs the player in.
        // ==============================================================================
        public async Task SyncWithServer()
        {
            if (AuthManager.Instance == null || string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
            {
                Debug.LogWarning("[SaveManager] Cannot sync with server: Not logged in.");
                return;
            }

            Debug.Log("[SaveManager] Syncing progression and subscriptions with the backend...");

            // 1. Fetch Backend/LMS Subscription Status
            var accessData = await AuthManager.Instance.GetMyAccess();
            if (accessData != null)
            {
                SetBackendAccessStatus(accessData.can_play_paid_levels);
            }

            // 2. Fetch Level Progression (Catalogue)
            await SyncCatalogueOnlyAsync();
        }

        private async Task SyncCatalogueOnlyAsync()
        {
            if (_isSyncingCatalogue) return;
            if (AuthManager.Instance == null || string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
                return;

            _isSyncingCatalogue = true;
            try
            {
                using (UnityWebRequest request = new UnityWebRequest($"{BASE_URL}/catalogue", "GET"))
                {
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Accept", "application/json");
                    request.SetRequestHeader("Authorization", $"Bearer {AuthManager.Instance.CurrentBearerToken}");

                    var operation = request.SendWebRequest();
                    while (!operation.isDone) await Task.Yield();

                    if (request.responseCode == 200)
                    {
                        _serverCatalogue = JsonUtility.FromJson<ServerCatalogueResponse>(request.downloadHandler.text);
                        Debug.Log("[SaveManager] Server progression synced successfully!");
                        OnCatalogueSynced?.Invoke();
                    }
                    else
                    {
                        Debug.LogError($"[SaveManager] Failed to sync progression from server: {request.responseCode}");
                    }
                }
            }
            finally
            {
                _isSyncingCatalogue = false;
            }
        }

        #region Profile Operations

        public void UpdateProfile(string newName, string newEmail, PlayerGender newGender)
        {
            CurrentData.profile.playerName = newName;
            CurrentData.profile.email = newEmail;
            CurrentData.profile.gender = newGender;

            SyncWithGameContext();
            SaveGame();
        }

        #endregion

        #region Level Progression Operations

        public void CompleteLevel(int world, int level, float timeTaken, int hintsUsed)
        {
            CurrentData.SetLevelRecord(world, level, timeTaken, hintsUsed);
            SaveGame();
        }

        public bool IsServerLevelUnlocked(int worldNumber, int levelNumber)
        {
            if (_serverCatalogue == null || _serverCatalogue.categories == null)
                return false;

            string categoryCode = GetWorldCategoryCode(worldNumber);
            foreach (var cat in _serverCatalogue.categories)
            {
                if (cat.code != categoryCode || cat.difficulties == null) continue;
                foreach (var diff in cat.difficulties)
                {
                    if (diff.levels == null) continue;
                    foreach (var lvl in diff.levels)
                    {
                        if (lvl.number == levelNumber)
                        {
                            return !lvl.locked;
                        }
                    }
                }
            }

            return false;
        }

        public bool IsLevelUnlocked(int worldNumber, int levelNumber)
        {
            if (unlockAllLevels || HasActivePremiumAccess) return true;

            bool serverUnlocked = IsServerLevelUnlocked(worldNumber, levelNumber);
            bool localUnlocked = CurrentData != null && levelNumber <= CurrentData.highestUnlockedLevel;

            return serverUnlocked || localUnlocked;
        }

        public float GetBestTime(int worldNumber, int levelNumber)
        {
            float serverTime = -1f;

            if (_serverCatalogue != null && _serverCatalogue.categories != null)
            {
                string categoryCode = GetWorldCategoryCode(worldNumber);
                foreach (var cat in _serverCatalogue.categories)
                {
                    if (cat.code == categoryCode)
                    {
                        foreach (var diff in cat.difficulties)
                        {
                            foreach (var lvl in diff.levels)
                            {
                                if (lvl.number == levelNumber && lvl.best_duration_ms > 0)
                                {
                                    serverTime = lvl.best_duration_ms / 1000f;
                                }
                            }
                        }
                    }
                }
            }

            var record = CurrentData.GetLevelRecord(levelNumber, worldNumber);
            float localTime = record != null ? record.bestTimeInSeconds : -1f;

            if (serverTime > 0 && localTime > 0) return Mathf.Min(serverTime, localTime);
            if (serverTime > 0) return serverTime;
            return localTime;
        }

        public bool IsLevelCompleted(int worldNumber, int levelNumber)
        {
            bool serverCompleted = false;

            if (_serverCatalogue != null && _serverCatalogue.categories != null)
            {
                string categoryCode = GetWorldCategoryCode(worldNumber);
                foreach (var cat in _serverCatalogue.categories)
                {
                    if (cat.code == categoryCode)
                    {
                        foreach (var diff in cat.difficulties)
                        {
                            foreach (var lvl in diff.levels)
                            {
                                if (lvl.number == levelNumber)
                                {
                                    serverCompleted = lvl.completed;
                                }
                            }
                        }
                    }
                }
            }

            var record = CurrentData.GetLevelRecord(levelNumber, worldNumber);
            bool localCompleted = record != null;

            return serverCompleted || localCompleted;
        }

        private string GetWorldCategoryCode(int world)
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

        #endregion

        #region Subscription Operations

        /// <summary>
        /// Called by StorePage (Google Play / Apple IAP / Editor Fake Store).
        /// </summary>
        public void SetSubscriptionStatus(bool isStoreActive)
        {
            _hasStoreSubscription = isStoreActive;
            _hasReceivedStoreStatus = true;
            RecalculateSubscriptionStatus();
        }

        /// <summary>
        /// Called internally from AuthManager /me/access or /me/lms/sync.
        /// </summary>
        public void SetBackendAccessStatus(bool canPlayPaidLevels)
        {
            _hasBackendAccess = canPlayPaidLevels;
            _hasReceivedBackendStatus = true;
            RecalculateSubscriptionStatus();
        }

        private void RecalculateSubscriptionStatus()
        {
            if (CurrentData == null) return;

            bool effective = HasActivePremiumAccess;
            if (CurrentData.isPremiumSubscribed != effective)
            {
                CurrentData.isPremiumSubscribed = effective;
                SaveGame();
                Debug.Log($"[SaveManager] Effective premium status updated: {effective} (Store={_hasStoreSubscription}, Backend={_hasBackendAccess})");
            }

            OnSubscriptionStatusChanged?.Invoke(effective);
        }

        #endregion

        public string GetLevelUUID(int worldNumber, int levelNumber)
        {
            if (_serverCatalogue == null || _serverCatalogue.categories == null) return null;

            string categoryCode = GetWorldCategoryCode(worldNumber);
            foreach (var cat in _serverCatalogue.categories)
            {
                if (cat.code != categoryCode) continue;
                foreach (var diff in cat.difficulties)
                {
                    foreach (var lvl in diff.levels)
                    {
                        if (lvl.number == levelNumber) return lvl.id;
                    }
                }
            }
            return null;
        }

        // --- JSON STRUCTS FOR THE BACKEND CATALOGUE ---
        [Serializable]
        public class ServerCatalogueResponse
        {
            public ServerCatalogueCategory[] categories;
        }

        [Serializable]
        public class ServerCatalogueCategory
        {
            public string code;
            public ServerCatalogueDifficulty[] difficulties;
        }

        [Serializable]
        public class ServerCatalogueDifficulty
        {
            public ServerCatalogueLevel[] levels;
        }

        [Serializable]
        public class ServerCatalogueLevel
        {
            public string id;
            public int number;
            public bool locked;
            public bool completed;
            public int best_duration_ms;
        }
    }
}