using UnityEngine;

namespace GOAP
{
    public class BotIdleState : BotState
    {
        public BotIdleState(BotController bot, BotStateMachine sm, string anim)
            : base(bot, sm, anim) { }

        public override void Enter()
        {
            base.Enter();
            bot.Agent.ResetPath();
        }

        public override void LogicUpdate()
        {
            bot.Animator.SetFloat("speed", 0f);
        }
    }
}