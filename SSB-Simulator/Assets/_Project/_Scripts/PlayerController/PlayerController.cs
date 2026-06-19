using UnityEngine;
using UnityEngine.InputSystem;
using StateMachine;

public class PlayerController : MonoBehaviour
{
    #region Config

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float sprintSpeed = 12f;
    [SerializeField] private float acceleration = 50f;
    [SerializeField] private float deceleration = 60f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] [Range(0f, 1f)] private float airControl = 0.6f;

    [Header("Gravity & Jump")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float maxFallSpeed = -40f;
    [SerializeField] private float groundedDownForce = -2f;
    [SerializeField] private float jumpForce = 10f;
    [SerializeField] private float coyoteTime = 0.15f;
    [SerializeField] private float jumpBufferTime = 0.1f;

    [Header("Ground Check")]
    [SerializeField] private float groundCheckRadius = 0.35f;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private Transform groundCheck;

    [Header("Slope")]
    [SerializeField] private float maxSlopeAngle = 45f;
    [SerializeField] private float slideSpeed = 5f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 20f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 1f;

    [Header("References")]
    [SerializeField] private Transform cameraReference;
    [SerializeField] private Transform teleportPosition;

    [Header("Debug")]
    [SerializeField] private bool debug_IsGrounded;

    #endregion

    #region Public Properties (read by states)

    public float WalkSpeed        => walkSpeed;
    public float RunSpeed         => runSpeed;
    public float SprintSpeed      => sprintSpeed;
    public float Acceleration     => acceleration;
    public float Deceleration     => deceleration;
    public float RotationSpeed    => rotationSpeed;
    public float AirControl       => airControl;
    public float Gravity          => gravity;
    public float MaxFallSpeed     => maxFallSpeed;
    public float GroundedDownForce => groundedDownForce;
    public float JumpForce        => jumpForce;
    public float MaxSlopeAngle    => maxSlopeAngle;
    public float SlideSpeed       => slideSpeed;
    public float DashSpeed        => dashSpeed;
    public float DashDuration     => dashDuration;
    public float DashCooldown     => dashCooldown;
    public Transform CameraReference => cameraReference;

    #endregion

    #region Runtime State

    public bool IsGrounded        { get; private set; }
    public bool IsOnSlope         { get; private set; }
    public RaycastHit SlopeHit    { get; private set; }
    public float VerticalVelocity { get; set; }
    public Vector3 CurrentMovementVelocity { get; set; }
    public float CoyoteTimeCounter  { get; set; }
    public float JumpBufferCounter  { get; set; }
    public bool CanAirDash          { get; set; }
    public float DashCooldownTimer  { get; set; }

    #endregion

    #region Input

    public Vector2 MovementInput { get; private set; }
    public bool SprintInput      { get; private set; }
    public bool HasDashInput     => _dashInputPressed;
    public void ClearDashInput() => _dashInputPressed = false;

    private bool _jumpInputPressed;
    private bool _dashInputPressed;

    #endregion

    #region Components

    public Animator Animator                     { get; private set; }
    public CharacterController CharacterController { get; private set; }

    #endregion

    #region State Machine & States

    public PlayerStateMachine     StateMachine    { get; private set; }
    public PlayerLocomotionState  LocomotionState { get; private set; }
    public PlayerLandState        LandState       { get; private set; }
    public PlayerJumpState        JumpState       { get; private set; }
    public PlayerFallState        FallState       { get; private set; }
    public PlayerDashState        DashState       { get; private set; }

    #endregion

    #region Animator Hashes

    private static readonly int AnimMoveX = Animator.StringToHash("moveX");
    private static readonly int AnimMoveY = Animator.StringToHash("moveY");

    #endregion

    private Collider[] groundHitColliders = new Collider[4];

    #region Unity Lifecycle

    void Awake()
    {
        StateMachine    = new PlayerStateMachine();
        LocomotionState = new PlayerLocomotionState(this, StateMachine, "move");
        LandState       = new PlayerLandState      (this, StateMachine, "jumpLand");
        JumpState       = new PlayerJumpState       (this, StateMachine, "jumpBegin");
        FallState       = new PlayerFallState       (this, StateMachine, "jumpInAir");
        DashState       = new PlayerDashState       (this, StateMachine, "dash");
    }

    void Start()
    {
        Animator            = GetComponent<Animator>();
        CharacterController = GetComponent<CharacterController>();
        CanAirDash          = true;
        StateMachine.InitializeState(LocomotionState);
    }

    void Update()
    {
        UpdateGroundCheck();
        UpdateCoyoteTimer();
        UpdateJumpBuffer();
        UpdateDashCooldown();

        debug_IsGrounded = IsGrounded;

        StateMachine.CurrentState.LogicUpdate();
    }

    #endregion

    #region Shared Methods (called by states)

    /// <summary>
    /// Returns moveAmount (0-1). controlMultiplier reduces acceleration in air.
    /// </summary>
    public float CalculateMovement(float controlMultiplier)
    {
        float moveAmount = Mathf.Clamp01(Mathf.Abs(MovementInput.x) + Mathf.Abs(MovementInput.y));

        float targetSpeed = 0f;
        if (moveAmount > 0f)
        {
            if (SprintInput && moveAmount > 0.5f)      targetSpeed = sprintSpeed;
            else if (moveAmount > 0.5f)                targetSpeed = runSpeed;
            else                                       targetSpeed = walkSpeed;
        }

        Vector3 moveDir = cameraReference.forward * MovementInput.y + cameraReference.right * MovementInput.x;
        moveDir.y = 0f;
        moveDir.Normalize();

        Vector3 targetVelocity = moveDir * targetSpeed;
        float accelRate = (targetVelocity.sqrMagnitude > 0.01f) ? acceleration : deceleration;
        accelRate *= controlMultiplier;

        CurrentMovementVelocity = Vector3.MoveTowards(CurrentMovementVelocity, targetVelocity, accelRate * Time.deltaTime);

        if (IsOnSlope && VerticalVelocity <= 0f)
            CurrentMovementVelocity = Vector3.ProjectOnPlane(CurrentMovementVelocity, SlopeHit.normal);

        return moveAmount;
    }

    public void HandleRotation()
    {
        Vector3 targetDir = cameraReference.forward * MovementInput.y + cameraReference.right * MovementInput.x;
        targetDir.y = 0f;
        targetDir.Normalize();

        if (targetDir.sqrMagnitude < 0.01f) return;

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(targetDir),
            rotationSpeed * Time.deltaTime);
    }

    public void ApplyFinalMovement()
    {
        Vector3 slopeSlide = Vector3.zero;
        if (IsGrounded && !IsOnSlope)
        {
            if (Physics.Raycast(groundCheck.position, Vector3.down, out RaycastHit steepHit, groundCheckRadius + 0.5f, groundMask))
            {
                if (Vector3.Angle(steepHit.normal, Vector3.up) > maxSlopeAngle)
                    slopeSlide = Vector3.ProjectOnPlane(Vector3.down * slideSpeed, steepHit.normal);
            }
        }

        CharacterController.Move((CurrentMovementVelocity + slopeSlide + Vector3.up * VerticalVelocity) * Time.deltaTime);
    }

    public void ApplyLocomotionAnimator(float moveAmount)
    {
        float target = Mathf.Lerp(0f, SprintInput ? 1.5f : 1f, moveAmount);
        Animator.SetFloat(AnimMoveY, target, 0.1f, Time.deltaTime);
        Animator.SetFloat(AnimMoveX, 0f);
    }

    #endregion

    #region Private Helpers

    private void UpdateGroundCheck()
    {
        int hitCount = Physics.OverlapSphereNonAlloc(groundCheck.position, groundCheckRadius, groundHitColliders, groundMask);
        IsGrounded = hitCount > 0;

        IsOnSlope = false;
        if (IsGrounded && Physics.Raycast(groundCheck.position, Vector3.down, out RaycastHit hit, groundCheckRadius + 0.5f, groundMask))
        {
            float angle = Vector3.Angle(hit.normal, Vector3.up);
            IsOnSlope = angle > 0f && angle <= maxSlopeAngle;
            SlopeHit = hit;
        }
    }

    private void UpdateCoyoteTimer()
    {
        if (IsGrounded) CoyoteTimeCounter = coyoteTime;
        else            CoyoteTimeCounter -= Time.deltaTime;
    }

    private void UpdateJumpBuffer()
    {
        if (_jumpInputPressed)
        {
            JumpBufferCounter = jumpBufferTime;
            _jumpInputPressed = false;
        }
        else
            JumpBufferCounter -= Time.deltaTime;
    }

    private void UpdateDashCooldown()
    {
        if (DashCooldownTimer > 0f)
            DashCooldownTimer -= Time.deltaTime;
    }

    #endregion

    #region Animation Events

    private void AnimationTrigger()       => StateMachine.CurrentState.AnimationTrigger();
    private void AnimationFinishTrigger() => StateMachine.CurrentState.AnimationFinishTrigger();

    #endregion

    #region Input Callbacks

    public void OnMoveInput(InputAction.CallbackContext context)
        => MovementInput = context.ReadValue<Vector2>();

    public void OnSprintInput(InputAction.CallbackContext context)
        => SprintInput = context.performed;

    public void OnJumpInput(InputAction.CallbackContext context)
    { if (context.performed) _jumpInputPressed = true; }

    public void OnDashInput(InputAction.CallbackContext context)
    { if (context.performed) _dashInputPressed = true; }

    public void OnTeleportInput(InputAction.CallbackContext context)
    {
        if (context.performed && teleportPosition != null)
        {
            CharacterController.enabled = false;
            transform.SetPositionAndRotation(teleportPosition.position, transform.rotation);
            CharacterController.enabled = true;
            VerticalVelocity = 0f;
        }
    }

    #endregion

    #region Gizmos

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }

    #endregion
}