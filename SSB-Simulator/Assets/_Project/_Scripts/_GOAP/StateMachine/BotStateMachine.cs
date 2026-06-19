using UnityEngine;

namespace GOAP
{
    public class BotStateMachine
    {
        public BotState CurrentState { get; private set; }

        public void Initialize(BotState startingState)
        {
            CurrentState = startingState;
            CurrentState.Enter();
        }

        public void ChangeState(BotState newState)
        {
            CurrentState.Exit();
            CurrentState = newState;
            CurrentState.Enter();
        }

        public void Update() => CurrentState?.LogicUpdate();
    }
}