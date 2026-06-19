using UnityEngine;
using UnityEngine.AI;

namespace GOAP
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Animator))]
    public class BotController : MonoBehaviour
    {
        [Header("Jump")]
        [SerializeField] private float _jumpForce = 8f;
        [SerializeField] private float _gravity = -20f;
        [SerializeField] private float _groundCheckRadius = 0.3f;
        [SerializeField] private LayerMask _groundMask;
        [SerializeField] private Transform _groundCheck;

        public NavMeshAgent Agent { get; private set; }
        public Animator Animator { get; private set; }
        public BotStateMachine StateMachine { get; private set; }
        public float JumpForce => _jumpForce;
        public float Gravity => _gravity;

        // States
        public BotIdleState IdleState { get; private set; }
        public BotMoveState MoveState { get; private set; }
        public BotJumpState JumpState { get; private set; }

        // Runtime
        public bool IsGrounded { get; private set; }
        public float VerticalVelocity { get; set; }

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Animator = GetComponent<Animator>();

            StateMachine = new BotStateMachine();
            IdleState = new BotIdleState(this, StateMachine, "idle");
            MoveState = new BotMoveState(this, StateMachine, "move");
            JumpState = new BotJumpState(this, StateMachine, "jump");
        }

        private void Start()
        {
            StateMachine.Initialize(IdleState);
        }

        private void Update()
        {
            UpdateGroundCheck();
            StateMachine.Update();
        }

        private void UpdateGroundCheck()
        {
            IsGrounded = Physics.CheckSphere(
                _groundCheck.position, _groundCheckRadius, _groundMask);
        }

        public void MoveTo(Vector3 destination)
        {
            Agent.SetDestination(destination);
            if (StateMachine.CurrentState != MoveState)
                StateMachine.ChangeState(MoveState);
        }

        public void Stop()
        {
            Agent.ResetPath();
            if (StateMachine.CurrentState != IdleState)
                StateMachine.ChangeState(IdleState);
        }

        public void Jump()
        {
            StateMachine.ChangeState(JumpState);
        }

        public bool HasReachedDestination()
        {
            if (Agent.pathPending) return false;
            if (Agent.remainingDistance > Agent.stoppingDistance) return false;

            // Agent has stopped or nearly stopped
            return !Agent.hasPath || Agent.velocity.sqrMagnitude < 0.01f;
        }
    }
}