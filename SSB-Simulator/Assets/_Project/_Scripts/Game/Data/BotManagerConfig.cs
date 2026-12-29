using UnityEngine;

namespace SSB
{
    [CreateAssetMenu(fileName = "NewBotManagerConfig", menuName = "SSB/Bot Manager Config")]
    public class BotManagerConfig : ScriptableObject
    {
        [Header("Bot Settings")]
        public GameObject botMalePrefab;
        public GameObject botFemalePrefab;
        public int defaultBotCount = 3;
        public float botSpawnSpace = 2f;

        [Header("Time Settings")]
        public int easyTime = 300;
        public int mediumTime = 480;
        public int hardTime = 600;
        public int wrongPlacementTimePenalty = 10;

        [Header("Hint Settings")]
        public float timePenaltySeconds = 30f;
        public float hintDuration = 5f;

        [Header("Camera Settings")]
        public float xGain = 150f;
        public float yGain = 150f;
        public float xGain_Editor = 1f;
        public float yGain_Editor = 1f;

        [Header("Cinematic Settings")]
        public bool playIntroCinematic = true;
        public float introDuration = 4f;

        [Header("UI Prefabs")]
        public GameObject botButtonPrefab;
        public GameObject structureButtonPrefab;

        [Header("Text Information")]
        [TextArea] public string wrongItemPlacementText = "Invalid Placement. Planks must connect to white zones.";
        [TextArea] public string touchedHazardArea = "Penalty: You touched a hazard zone!";
        [TextArea] public string itemOverloadText = "Rule Violation: Capacity limit exceeded!";

        [Header("Gameplay Audio")]
        public AudioClip invalidPlacementSound;
        public AudioClip hazardTouchedSound;
        public AudioClip levelCompleteSound;
        public AudioClip levelFailedSound;
    }
}