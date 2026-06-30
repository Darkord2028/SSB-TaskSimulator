using UnityEngine;
using System.Collections.Generic;

namespace SSB
{
    public class HintSystem : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private float timePenaltySeconds = 180f;
        [SerializeField] private float hintDuration = 5f;

        public int HintsUsed { get; private set; }

        private LevelGoal _levelGoal;
        private CountdownTimer _hintTimer;
        private ItemPlacePoint _activeHintPoint;

        private void Update()
        {
            _hintTimer.Tick(Time.deltaTime);

            if (_hintTimer.JustFinished)
                ClearHint();
        }

        public void UseHint()
        {
            if (_levelGoal == null)
            {
                _levelGoal = GameContext.Instance.LevelGoal;
            }

            List<ItemPlacePoint> unsolved = _levelGoal.GetUnsolvedPoints();
            if (unsolved.Count == 0) return;

            HintsUsed++;
            ClearHint();

            _activeHintPoint = unsolved[0];
            _activeHintPoint.SetHintHighlight(true);

            _levelGoal.DeductTime(timePenaltySeconds);
            _hintTimer.Start(hintDuration);
        }

        private void ClearHint()
        {
            if (_activeHintPoint != null)
            {
                _activeHintPoint.SetHintHighlight(false);
                _activeHintPoint = null;
            }
        }
    }
}