using UnityEngine;
using UnityEngine.Events;

namespace SSB
{
    public class LevelGoal : MonoBehaviour
    {
        [SerializeField] private Transform goalTrigger;
        [SerializeField] private int botsRequired = 1; // how many bots must reach goal

        public UnityEvent OnLevelComplete;

        private int _botsReached;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<BotController>() != null)
            {
                _botsReached++;
                if (_botsReached >= botsRequired)
                    OnLevelComplete?.Invoke();
            }
        }
    }
}