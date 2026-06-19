using UnityEngine;

namespace GOAP
{
    [System.Serializable]
    public class MoveToItemStrategy : IActionStrategy
    {
        [SerializeField] private float _range = 1.5f;

        public bool CanRun(GoapAgent agent)
        {
            var requested = agent.blackboard.Get<ItemBase>("requestedTarget");
            return requested != null || ItemRegistry.GetNearest(agent.BotController.transform.position) != null;
        }

        public void OnStart(GoapAgent agent)
        {
            var requested = agent.blackboard.Get<ItemBase>("requestedTarget");
            var target = requested != null
                ? requested.transform
                : ItemRegistry.GetNearest(agent.BotController.transform.position)?.transform;

            if (target == null) return;

            agent.blackboard.Set("itemTarget", target);
            agent.BotController.Agent.stoppingDistance = _range;
            agent.BotController.MoveTo(target.position);
        }

        public ActionStatus OnUpdate(GoapAgent agent)
        {
            var target = agent.blackboard.Get<Transform>("itemTarget");
            if (target == null) return ActionStatus.Failed;

            if (agent.BotController.HasReachedDestination())
                return ActionStatus.Success;

            return ActionStatus.Running;
        }

        public void OnEnd(GoapAgent agent)
        {
            agent.BotController.Agent.stoppingDistance = 0f;
            agent.BotController.Stop();
        }
    }
}