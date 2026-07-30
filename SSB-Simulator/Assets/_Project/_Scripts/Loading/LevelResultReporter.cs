using TMPro;
using UnityEngine;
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

        private LevelGoal _levelGoal;
        private HintSystem _hintSystem;
        private float _startTime;
        private bool _reported;

        private void Start()
        {
            _levelGoal = GameContext.Instance.LevelGoal;
            _hintSystem = GameContext.Instance.HintSystem;
            _startTime = Time.time;

            if (levelShowText != null)
            {
                SetLevelText(levelShowText);
            }

            if (_levelGoal != null)
            {
                _levelGoal.OnLevelComplete.AddListener(OnComplete);
                _levelGoal.OnLevelLost.AddListener(OnLost);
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
                _levelGoal.OnLevelComplete.RemoveListener(OnComplete);
                _levelGoal.OnLevelLost.RemoveListener(OnLost);
            }
        }

        private void OnComplete()
        {
            SendResult(true);
        }

        private void OnLost()
        {
            SendResult(false);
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