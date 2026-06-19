using UnityEngine;

namespace GOAP
{
    [System.Serializable]
    public class MoveToPointStrategy : IActionStrategy
    {
        public bool CanRun(GoapAgent agent)
        {
            return agent.blackboard.Has("targetPoint");
        }

        public void OnStart(GoapAgent agent)
        {
            var point = agent.blackboard.Get<Vector3>("targetPoint");
            agent.BotController.MoveTo(point);
        }

        public ActionStatus OnUpdate(GoapAgent agent)
        {
            if (agent.BotController.HasReachedDestination())
                return ActionStatus.Success;

            return ActionStatus.Running;
        }

        public void OnEnd(GoapAgent agent) { }
    }
}