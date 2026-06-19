using UnityEngine;

namespace GOAP
{
    public class BotJumpState : BotState
    {
        private float _verticalVelocity;
        private bool _hasJumped;

        public BotJumpState(BotController bot, BotStateMachine sm, string anim)
            : base(bot, sm, anim) { }

        public override void Enter()
        {
            base.Enter();
            _verticalVelocity = bot.JumpForce;
            _hasJumped = false;
            bot.Agent.enabled = false; // disable NavMesh during jump
        }

        public override void LogicUpdate()
        {
            _verticalVelocity += bot.Gravity * Time.deltaTime;

            var move = new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime;
            bot.transform.position += move;

            // Allow landing after initial upward phase
            if (_verticalVelocity < 0f) _hasJumped = true;

            if (_hasJumped && bot.IsGrounded)
            {
                bot.Agent.enabled = true; // re-enable NavMesh
                stateMachine.ChangeState(bot.IdleState);
            }
        }

        public override void Exit()
        {
            base.Exit();
            bot.Agent.enabled = true;
        }
    }
}