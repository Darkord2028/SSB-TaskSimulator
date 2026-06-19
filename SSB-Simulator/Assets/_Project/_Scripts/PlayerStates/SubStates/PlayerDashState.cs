using UnityEngine;
using StateMachine;

public class PlayerDashState : PlayerAirborneState
{
    private float dashTimer;
    private Vector3 dashDirection;

    public PlayerDashState(PlayerController player, PlayerStateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();

        dashDirection = player.CameraReference.forward * player.MovementInput.y
                      + player.CameraReference.right  * player.MovementInput.x;
        dashDirection.y = 0f;
        dashDirection.Normalize();

        if (dashDirection.sqrMagnitude < 0.01f)
            dashDirection = player.transform.forward;

        player.VerticalVelocity = 0f;
        player.CanAirDash = false;
        player.DashCooldownTimer = player.DashCooldown;
        dashTimer = player.DashDuration;
    }

    public override void LogicUpdate()
    {
        // NO base.LogicUpdate() — we skip gravity and air movement entirely
        dashTimer -= Time.deltaTime;

        player.CharacterController.Move(dashDirection * player.DashSpeed * Time.deltaTime);
        player.HandleRotation();

        if (dashTimer <= 0f)
        {
            // Bleed remaining momentum into fall state
            player.CurrentMovementVelocity = dashDirection * player.RunSpeed;
            stateMachine.ChangeState(player.FallState);
        }
    }

    // Can't land mid-dash
    protected override void HandleLanding() { }
}