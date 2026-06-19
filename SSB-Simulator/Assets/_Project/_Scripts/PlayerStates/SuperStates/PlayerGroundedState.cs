using UnityEngine;

namespace StateMachine
{
    public class PlayerGroundedState : PlayerState
    {
        public PlayerGroundedState(PlayerController player, PlayerStateMachine stateMachine, string animBoolName)
            : base(player, stateMachine, animBoolName) { }

        public override void Enter()
        {
            base.Enter();
            player.CanAirDash = true;
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();

            // Gravity — keep pinned to ground
            player.VerticalVelocity = player.GroundedDownForce;

            // Fell off a ledge
            if (!player.IsGrounded && player.CoyoteTimeCounter <= 0f)
            {
                stateMachine.ChangeState(player.FallState);
            }

            // Jump check — universal for all grounded sub-states
            if (player.CoyoteTimeCounter > 0f && player.JumpBufferCounter > 0f)
            {
                player.VerticalVelocity = player.JumpForce;
                player.CoyoteTimeCounter = 0f;
                player.JumpBufferCounter = 0f;
                stateMachine.ChangeState(player.JumpState);
                return;
            }
        }
    }
}