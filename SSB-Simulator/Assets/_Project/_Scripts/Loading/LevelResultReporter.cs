using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace SSB
{
    public class LevelResultReporter : MonoBehaviour
    {
        [SerializeField] private int world;
        [SerializeField] private int level;

        [Header("UI")]
        [SerializeField] private TextMeshProUGUI levelShowText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button[] restartLevelButtons;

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
                nextLevelButton.onClick.AddListener(LoadNextLevel);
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
            SendResult(true);
            ReportLevelCompletion(world, level, Time.time - _startTime, _hintSystem != null ? _hintSystem.HintsUsed : 0);
        }

        private void OnLost()
        {
            SendResult(false);
        }

        public void ReportLevelCompletion(int world, int level, float completionTime, int hintsUsed)
        {
            // Commit progress to disk
            SaveManager.Instance.CompleteLevel(world, level, completionTime, hintsUsed);

            // If an LMS email is configured, queue the REST API call
            //string playerEmail = SaveManager.Instance.CurrentData.profile.email;
            //if (!string.IsNullOrEmpty(playerEmail))
            //{
            //    SendResultsToLMS(playerEmail, levelNumber, completionTime, hintsUsed);
            //}
        }

        private void SendResult(bool completed)
        {
            if (_reported) return;
            _reported = true;

            var bridge = ReactBridge.Instance;
            if (bridge == null) return;

            var result = new LevelResult
            {
                userId = bridge.CurrentUser != null ? bridge.CurrentUser.userId : "",
                world = world,
                level = level,
                completionTimeSeconds = Time.time - _startTime,
                completed = completed,
                hintsUsed = _hintSystem != null ? _hintSystem.HintsUsed : 0
            };

            bridge.SendLevelResult(result);
        }

        private void SetLevelText(TextMeshProUGUI TMPro)
        {
            string worldName;
            switch (world)
            {
                case 1:
                    worldName = "PGT";
                    break;
                case 2:
                    worldName = "HGT";
                    break;
                case 3:
                    worldName = "CT";
                    break;
                case 4:
                    worldName = "FGT";
                    break;
                default:
                    worldName = $"World {world}";
                    break;
            }
            TMPro.text = $"{worldName} - Level {level}";
        }

        private void LoadNextLevel()
        {
            int nextLevel = level + 1;
            GameContext.Instance.SceneLoader.LoadLevel(world, nextLevel);
        }

        private void RestartLevel()
        {
            GameContext.Instance.SceneLoader.LoadLevel(world, level);
        }

        public int GetLevel() { return level; }
    }
}