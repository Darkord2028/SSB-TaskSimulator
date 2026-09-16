using System.IO;
using UnityEngine;

namespace SSB
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        public GameSaveData CurrentData { get; private set; }

        [Header("Debug Options")]
        [Tooltip("Check this to wipe all save data when the game boots.")]
        [SerializeField] private bool clearSaveOnStart = false;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, "ssb_save_data.json");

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

        private void Start()
        {
            Debug.LogError(CurrentData.isPremiumSubscribed);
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

        public bool IsLevelUnlocked(int levelNumber)
        {
            return levelNumber <= CurrentData.highestUnlockedLevel;
        }

        public float GetBestTime(int levelNumber)
        {
            var record = CurrentData.GetLevelRecord(levelNumber);
            return record != null ? record.bestTimeInSeconds : -1f;
        }

        #endregion

        #region Subscription Operations

        public void SetSubscriptionStatus(bool isActive)
        {
            if (CurrentData.isPremiumSubscribed != isActive)
            {
                CurrentData.isPremiumSubscribed = isActive;
                SaveGame();
                Debug.Log($"[SaveManager] Subscription status updated to: {isActive}");

                // Optional: Fire an event here if you need to instantly unlock UI buttons
            }
        }

        #endregion
    }
}