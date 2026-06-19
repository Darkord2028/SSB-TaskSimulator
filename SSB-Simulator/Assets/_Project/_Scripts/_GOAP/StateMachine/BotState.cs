using UnityEngine;

namespace GOAP
{
    public abstract class BotState
    {
        protected BotController bot;
        protected BotStateMachine stateMachine;
        protected string animBoolName;

        public BotState(BotController bot, BotStateMachine stateMachine, string animBoolName)
        {
            this.bot = bot;
            this.stateMachine = stateMachine;
            this.animBoolName = animBoolName;
        }

        public virtual void Enter()
        {
            if (!string.IsNullOrEmpty(animBoolName))
                bot.Animator.SetBool(animBoolName, true);
        }

        public virtual void Exit()
        {
            if (!string.IsNullOrEmpty(animBoolName))
                bot.Animator.SetBool(animBoolName, false);
        }

        public virtual void LogicUpdate() { }
    }
}