using StateMachine;
using UnityEngine;

public class PlayerLocomotionState : PlayerGroundedState
    {
        public PlayerLocomotionState(PlayerController player, PlayerStateMachine stateMachine, string animBoolName)
            : base(player, stateMachine, animBoolName) { }

        public override void LogicUpdate()
        {
            // Super state handles gravity + jump + fall-off-ledge
            base.LogicUpdate();

            // Movement
            float moveAmount = player.CalculateMovement(1f);
            player.HandleRotation();
            player.ApplyFinalMovement();
            player.ApplyLocomotionAnimator(moveAmount);
        }
    }