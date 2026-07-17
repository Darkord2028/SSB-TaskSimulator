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

        [Header("Hint Settings")]
        public float timePenaltySeconds = 180f;
        public float hintDuration = 5f;

        [Header("Camera Settings")]
        public float xGain = 150f;
        public float yGain = 150f;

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
    }
}