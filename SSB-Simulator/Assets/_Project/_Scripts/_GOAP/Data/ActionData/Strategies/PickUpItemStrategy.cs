using UnityEngine;

namespace GOAP
{
    [System.Serializable]
    public class PickUpItemStrategy : IActionStrategy
    {
        public bool CanRun(GoapAgent agent) => true;

        public void OnStart(GoapAgent agent) { }

        public ActionStatus OnUpdate(GoapAgent agent)
        {
            var target = agent.blackboard.Get<Transform>("itemTarget");
            Debug.Log($"[PickUp] target: {target?.name}");
            if (target != null && target.TryGetComponent<ItemBase>(out var item))
                item.OnPickedUp(agent);

            return ActionStatus.Success;
        }

        public void OnEnd(GoapAgent agent) { }
    }
}