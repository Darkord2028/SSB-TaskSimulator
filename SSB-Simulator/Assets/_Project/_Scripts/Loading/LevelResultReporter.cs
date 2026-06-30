using UnityEngine;

namespace SSB
{
    public class LevelResultReporter : MonoBehaviour
    {
        [SerializeField] private int world;
        [SerializeField] private int level;

        private LevelGoal _levelGoal;
        private HintSystem _hintSystem;
        private float _startTime;
        private bool _reported;

        private void Start()
        {
            _levelGoal = GameContext.Instance.LevelGoal;
            _hintSystem = GameContext.Instance.HintSystem;
            _startTime = Time.time;

            if (_levelGoal != null)
            {
                _levelGoal.OnLevelComplete.AddListener(OnComplete);
                _levelGoal.OnLevelLost.AddListener(OnLost);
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
    }
}