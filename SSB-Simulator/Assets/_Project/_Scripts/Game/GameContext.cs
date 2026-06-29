using UnityEngine;

namespace SSB
{
    public class GameContext : MonoBehaviour
    {
        public static GameContext Instance { get; private set; }

        [SerializeField] private BotManager botManager;
        [SerializeField] private LevelGoal levelGoal;

        public BotManager BotManager => botManager;
        public LevelGoal LevelGoal => levelGoal;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}