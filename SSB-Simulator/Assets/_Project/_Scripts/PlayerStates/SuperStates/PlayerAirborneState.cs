using UnityEngine;

namespace StateMachine
{
    public class PlayerAirborneState : PlayerState
    {
        public PlayerAirborneState(PlayerController player, PlayerStateMachine stateMachine, string animBoolName)
            : base(player, stateMachine, animBoolName) { }

        public override void LogicUpdate()
        {
            base.LogicUpdate();

            player.VerticalVelocity += player.Gravity * Time.deltaTime;
            player.VerticalVelocity = Mathf.Max(player.VerticalVelocity, player.MaxFallSpeed);

            player.CalculateMovement(player.AirControl);
            player.HandleRotation();

            if (player.HasDashInput && player.CanAirDash && player.DashCooldownTimer <= 0f)
            {
                player.ClearDashInput();
                stateMachine.ChangeState(player.DashState);
                return;
            }

            // Must be airborne for a minimum time before landing is allowed
            if (player.IsGrounded && Time.time >= startTime + 0.1f)
            {
                HandleLanding();
            }
        }

        protected virtual void HandleLanding()
        {
            float moveAmount = Mathf.Clamp01(Mathf.Abs(player.MovementInput.x) + Mathf.Abs(player.MovementInput.y));

            if (moveAmount > 0.1f)
                stateMachine.ChangeState(player.LocomotionState);
            else
                stateMachine.ChangeState(player.LandState);
        }
    }
}