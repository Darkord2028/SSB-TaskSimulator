using UnityEngine;
using StateMachine;

public class PlayerFallState : PlayerAirborneState
{
    public PlayerFallState(PlayerController player, PlayerStateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
        player.ApplyFinalMovement();
    }
}