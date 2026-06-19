using UnityEngine;

namespace StateMachine
{
    public class PlayerState
    {
        protected PlayerController player;
        protected PlayerStateMachine stateMachine;
        protected string animBoolName;
        protected bool isAnimationFinished;
        protected float startTime;

        public PlayerState(PlayerController player, PlayerStateMachine stateMachine, string animBoolName)
        {
            this.player = player;
            this.stateMachine = stateMachine;
            this.animBoolName = animBoolName;
        }

        public virtual void Enter()
        {
            startTime = Time.time;
            isAnimationFinished = false;

            if (!string.IsNullOrEmpty(animBoolName))
                player.Animator.SetBool(animBoolName, true);
        }

        public virtual void Exit()
        {
            if (!string.IsNullOrEmpty(animBoolName))
                player.Animator.SetBool(animBoolName, false);
        }

        public virtual void LogicUpdate() { }
        public virtual void AnimationTrigger() { }
        public virtual void AnimationFinishTrigger() => isAnimationFinished = true;
    }
}