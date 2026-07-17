using UnityEngine;

namespace SSB
{
    public class GameContext : MonoBehaviour
    {
        public static GameContext Instance { get; private set; }

        [SerializeField] private BotManager botManager;
        [SerializeField] private LevelGoal levelGoal;
        [SerializeField] private HintSystem hintSystem;
        [SerializeField] private SceneLoader sceneLoader;
        [SerializeField] private Camera bootCamera;
        [SerializeField] private bool isMale;

        public BotManager BotManager => botManager;
        public LevelGoal LevelGoal => levelGoal;
        public HintSystem HintSystem => hintSystem;
        public SceneLoader SceneLoader => sceneLoader;
        public bool IsMale => isMale;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (sceneLoader != null)
                sceneLoader.OnLoadStarted += ClearLevel;

            sceneLoader.LoadMenu();
        }

        public void RegisterLevel(BotManager bm, LevelGoal lg, HintSystem hs)
        {
            botManager = bm;
            levelGoal = lg;
            hintSystem = hs;

            
            if (bootCamera != null)
                bootCamera.gameObject.SetActive(false);
        }

        public void ClearLevel()
        {
            botManager = null;
            levelGoal = null;
            hintSystem = null;
        }

        public void SelectedMale(bool value)
        {
            isMale = value;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}