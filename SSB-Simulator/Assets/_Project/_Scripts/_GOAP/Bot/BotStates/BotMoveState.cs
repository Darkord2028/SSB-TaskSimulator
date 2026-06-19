using UnityEngine;

namespace GOAP
{
    public class BotMoveState : BotState
    {
        private static readonly int AnimSpeed = Animator.StringToHash("speed");

        public BotMoveState(BotController bot, BotStateMachine sm, string anim) : base(bot, sm, anim) { }

        public override void Enter()
        {
            base.Enter();
        }

        public override void LogicUpdate()
        {
            float speed = bot.Agent.velocity.magnitude / bot.Agent.speed;
            bot.Animator.SetFloat(AnimSpeed, speed);
        }

        public override void Exit()
        {
            base.Exit();
        }
    }
}