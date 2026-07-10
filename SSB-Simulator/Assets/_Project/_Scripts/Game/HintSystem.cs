using UnityEngine;
using System.Collections.Generic;

namespace SSB
{
    public class HintSystem : MonoBehaviour
    {
        private float timePenaltySeconds = 180f;
        private float hintDuration = 5f;

        public int HintsUsed { get; private set; }

        private LevelGoal _levelGoal;
        private CountdownTimer _hintTimer;

        private List<ItemPlacePoint> _activeHintPoints = new List<ItemPlacePoint>();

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

            foreach (ItemPlacePoint point in unsolved)
            {
                if (point != null)
                {
                    point.SetHintHighlight(true);
                    _activeHintPoints.Add(point);
                }
            }

            _levelGoal.DeductTime(timePenaltySeconds);
            _hintTimer.Start(hintDuration);
        }

        private void ClearHint()
        {
            foreach (ItemPlacePoint point in _activeHintPoints)
            {
                if (point != null)
                {
                    point.SetHintHighlight(false);
                }
            }

            _activeHintPoints.Clear();
        }

        public void SetTimePenalty(float timePenaltySeconds)
        {
            this.timePenaltySeconds = timePenaltySeconds;
        }

        public void SetHintDuration(float hintDuration)
        {
            this.hintDuration = hintDuration;
        }
    }
}