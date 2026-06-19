using StateMachine;

public class PlayerLandState : PlayerGroundedState
{
    public PlayerLandState(PlayerController player, PlayerStateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        // Decelerate to stop during land anim
        player.CalculateMovement(1f);
        player.ApplyFinalMovement();

        if (isAnimationFinished)
            stateMachine.ChangeState(player.LocomotionState);
    }
}