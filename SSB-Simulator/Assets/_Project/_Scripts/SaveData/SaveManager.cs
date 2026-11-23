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

        [Header("Debug Options")]
        [Tooltip("Check this to wipe all save data when the game boots.")]
        [SerializeField] private bool clearSaveOnStart = false;
        public bool unlockAllLevels = false;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, "ssb_save_data.json");
        private const string BASE_URL = "https://gameapi.veerashrayaacademy.com/api/v1";

        // We cache the server catalogue here so UI screens can query it instantly without lagging
        private ServerCatalogueResponse _serverCatalogue;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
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
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnAccessRefreshed += HandleAccessRefreshed;
                AuthManager.Instance.OnSessionExpired += HandleSessionExpired;
            }
        }

        private void OnDisable()
        {
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnAccessRefreshed -= HandleAccessRefreshed;
                AuthManager.Instance.OnSessionExpired -= HandleSessionExpired;
            }
        }

        private async void HandleAccessRefreshed(AuthManager.PlayerAccessData access)
        {
            // Re-fetch /catalogue and /me/access so paid level lock flags update immediately
            if (SaveManager.Instance != null)
            {
                await SaveManager.Instance.SyncWithServer();
            }
        }

        private void HandleSessionExpired()
        {
            ProfilePictureCache.ClearCache();
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.DeleteSaveData();
            }

            // Return to your Auth/Login scene
            GameContext.Instance.SceneLoader.LoadScene("AuthScene");
        }

        public void SaveGame()
        {
            try
            {
                string json = JsonUtility.ToJson(CurrentData, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (System.Exception ex)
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
                catch (System.Exception ex)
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
        // Call this exactly once right after AuthManager successfully logs the player in.
        // ==============================================================================
        public async Task SyncWithServer()
        {
            if (AuthManager.Instance == null || string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
            {
                Debug.LogWarning("[SaveManager] Cannot sync with server: Not logged in.");
                return;
            }

            Debug.Log("[SaveManager] Syncing progression and subscriptions with the backend...");

            // 1. Fetch Subscription Status
            var accessData = await AuthManager.Instance.GetMyAccess();
            if (accessData != null)
            {
                SetSubscriptionStatus(accessData.can_play_paid_levels);
            }

            // 2. Fetch Level Progression (Catalogue)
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
                }
                else
                {
                    Debug.LogError($"[SaveManager] Failed to sync progression from server: {request.responseCode}");
                }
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
            // Save locally immediately so the UI feels fast
            CurrentData.SetLevelRecord(world, level, timeTaken, hintsUsed);
            SaveGame();

            // Note: The actual upload to the server happens in your LevelResultReporter.cs
        }

        public bool IsLevelUnlocked(int worldNumber, int levelNumber)
        {
            if (unlockAllLevels) return true;

            bool serverUnlocked = false;

            // 1. Check Server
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
                                    serverUnlocked = !lvl.locked;
                                    break;
                                }
                            }
                        }
                    }
                }
            }

            // 2. Check Local
            bool localUnlocked = levelNumber <= CurrentData.highestUnlockedLevel;

            // If EITHER the server or local says it's unlocked, let the player in!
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
                                    serverTime = lvl.best_duration_ms / 1000f; // Convert ms to seconds
                                }
                            }
                        }
                    }
                }
            }

            var record = CurrentData.GetLevelRecord(levelNumber, worldNumber);
            float localTime = record != null ? record.bestTimeInSeconds : -1f;

            // Return the fastest time between the server and local save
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

            // Check Local
            var record = CurrentData.GetLevelRecord(levelNumber, worldNumber);
            bool localCompleted = record != null;

            // If EITHER the server or local says it's completed, show the checkmark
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

        public void SetSubscriptionStatus(bool isActive)
        {
            if (CurrentData.isPremiumSubscribed != isActive)
            {
                CurrentData.isPremiumSubscribed = isActive;
                SaveGame();
                Debug.Log($"[SaveManager] Subscription status synced with server: {isActive}");
            }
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