using UnityEngine;

namespace GOAP
{
    [System.Serializable]
    public class DropItemStrategy : IActionStrategy
    {
        public bool CanRun(GoapAgent agent)
        {
            return agent.blackboard.Has("requestedTarget");
        }

        public void OnStart(GoapAgent agent) { }

        public ActionStatus OnUpdate(GoapAgent agent)
        {
            var item = agent.blackboard.Get<ItemBase>("requestedTarget");
            if (item != null)
            {
                item.OnDrop(agent);
            }

            return ActionStatus.Success;
        }

        public void OnEnd(GoapAgent agent) { }
    }
}