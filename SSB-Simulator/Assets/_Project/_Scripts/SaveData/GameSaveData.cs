using System;
using System.Collections.Generic;
using UnityEngine;

namespace SSB
{
    public enum PlayerGender
    {
        Male,
        Female
    }

    [Serializable]
    public class PlayerProfile
    {
        public string playerName = "Cadet";
        public string email = "";
        public PlayerGender gender = PlayerGender.Male;
    }

    [Serializable]
    public class LevelRecord
    {
        public int world;
        public int level;
        public bool isCompleted;
        public float bestTimeInSeconds = float.MaxValue;
        public int hintsUsed;
        public string completionDate;
    }

    [Serializable]
    public class GameSaveData
    {
        public PlayerProfile profile = new PlayerProfile();
        public List<LevelRecord> levels = new List<LevelRecord>();
        public int highestUnlockedLevel = 1;

        public bool isPremiumSubscribed = false;

        public LevelRecord GetLevelRecord(int levelNumber, int worldNumber)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i].level == levelNumber && levels[i].world == worldNumber)
                    return levels[i];
            }
            return null;
        }

        public void SetLevelRecord(int world, int level, float completionTime, int hints)
        {
            LevelRecord record = GetLevelRecord(level, world);

            if (record == null)
            {
                record = new LevelRecord { world = world, level = level };
                levels.Add(record);
            }

            record.isCompleted = true;
            if (completionTime < record.bestTimeInSeconds)
            {
                record.bestTimeInSeconds = completionTime;
            }

            record.hintsUsed = hints;
            record.completionDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

            if (level >= highestUnlockedLevel)
            {
                highestUnlockedLevel = level + 1;
            }
        }
    }
}