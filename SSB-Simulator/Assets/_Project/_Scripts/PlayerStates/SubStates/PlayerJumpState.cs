using StateMachine;
using UnityEngine;

public class PlayerJumpState : PlayerAirborneState
{
    public PlayerJumpState(PlayerController player, PlayerStateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void LogicUpdate()
    {
        // Super state handles gravity + air movement + dash + landing
        base.LogicUpdate();
        player.ApplyFinalMovement();

        // Jump Begin clip finishes → transition to Fall
        if (isAnimationFinished)
            stateMachine.ChangeState(player.FallState);
    }

    // Override: don't land during the initial jump rise
    protected override void HandleLanding() { }
}