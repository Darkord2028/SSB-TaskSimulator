using UnityEngine;

namespace GOAP
{
    [System.Serializable]
    public class JumpStrategy : IActionStrategy
    {
        public bool CanRun(GoapAgent agent)
        {
            return agent.BotController != null && agent.BotController.IsGrounded;
        }

        public void OnStart(GoapAgent agent)
        {
            agent.BotController.Jump();
        }

        public ActionStatus OnUpdate(GoapAgent agent)
        {
            if (agent.BotController.StateMachine.CurrentState == agent.BotController.IdleState)
                return ActionStatus.Success;

            return ActionStatus.Running;
        }

        public void OnEnd(GoapAgent agent) { }
    }
}