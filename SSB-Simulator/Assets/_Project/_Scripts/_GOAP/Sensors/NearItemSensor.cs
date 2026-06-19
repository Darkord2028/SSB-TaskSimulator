using UnityEngine;

namespace GOAP
{
    public class NearItemSensor : GoapSensor
    {
        [SerializeField] private float _range = 1.5f;

        public override void UpdateState()
        {
            var botPos = agent.BotController != null
                ? agent.BotController.transform.position
                : transform.position;

            var nearest = ItemRegistry.GetNearest(botPos);
            bool near = nearest != null &&
                Vector3.Distance(botPos, nearest.transform.position) <= _range;
            agent.worldState.Set("isNearItem", near);
        }
    }
}