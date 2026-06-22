using UnityEngine;
using UnityEngine.InputSystem;

namespace SSB
{
    public class BotController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float runSpeed = 8f;
        [SerializeField] private float sprintSpeed = 12f;
        [SerializeField] private float acceleration = 50f;
        [SerializeField] private float deceleration = 60f;
        [SerializeField] private float rotationSpeed = 15f;
        [SerializeField] private float airControlMultiplier = 0.4f;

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

        [Header("References")]
        [SerializeField] private Transform cameraReference;
        [SerializeField] private Transform teleportPosition;

        [Header("Debug")]
        [SerializeField] private bool isGrounded;
        [SerializeField] private bool isOnSlope;
        [SerializeField] private float currentSpeed;

        // Public Get
        public bool IsPossessed;

        // Cached Animator Hashes
        private static readonly int AnimMoveX = Animator.StringToHash("moveX");
        private static readonly int AnimMoveY = Animator.StringToHash("moveY");
        private static readonly int AnimIsGrounded = Animator.StringToHash("isGrounded");
        private static readonly int AnimJump = Animator.StringToHash("jump");

        // Input
        private Vector2 movementInput;
        private bool sprintInput;
        private bool jumpInputPressed;

        // Internal State
        private float verticalVelocity;
        private float moveAmount;
        private float coyoteTimeCounter;
        private float jumpBufferCounter;

        private bool wasGroundedLastFrame;
        private bool jumpHeld;

        private Vector3 currentMovementVelocity;
        private Vector3 targetMovementVelocity;
        private Vector3 flatMoveDirection;

        // Slope
        private Vector3 slopeSlideVelocity;
        private RaycastHit slopeHit;

        // Components
        private CharacterController characterController;
        private Animator animator;
        private PlayerItemHandler itemHandler;

        private Collider[] groundHitColliders = new Collider[4];

        void Start()
        {
            characterController = GetComponent<CharacterController>();
            animator = GetComponent<Animator>();
            itemHandler = GetComponent<PlayerItemHandler>();

            if (cameraReference == null) cameraReference = Camera.main.transform;
        }

        void Update()
        {
            UpdateGroundCheck();
            UpdateGravity();

            if (IsPossessed)
            {
                UpdateTimers();
                UpdateJump();

                CalculateMovement();
                HandleRotation();

                ApplyFinalMovement();
            }

            UpdateAnimator();
        }

        #region Core Systems

        private void UpdateGroundCheck()
        {
            wasGroundedLastFrame = isGrounded;

            int hitCount = Physics.OverlapSphereNonAlloc(
                groundCheck.position, groundCheckRadius, groundHitColliders, groundMask);
            isGrounded = hitCount > 0;

            // Check slope
            isOnSlope = false;
            if (isGrounded)
            {
                if (Physics.Raycast(groundCheck.position, Vector3.down, out slopeHit, groundCheckRadius + 0.5f, groundMask))
                {
                    float slopeAngle = Vector3.Angle(slopeHit.normal, Vector3.up);
                    isOnSlope = slopeAngle > 0f && slopeAngle <= maxSlopeAngle;
                }
            }

            if (isGrounded && !wasGroundedLastFrame)
            {
                OnLanded();
            }
        }

        private void UpdateTimers()
        {
            if (isGrounded)
            {
                coyoteTimeCounter = coyoteTime;
            }
            else
            {
                coyoteTimeCounter -= Time.deltaTime;
            }

            if (jumpInputPressed)
            {
                jumpBufferCounter = jumpBufferTime;
                jumpInputPressed = false;
            }
            else
            {
                jumpBufferCounter -= Time.deltaTime;
            }
        }

        private void UpdateGravity()
        {
            if (isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedDownForce;
            }
            else
            {
                float appliedGravity = (!jumpHeld && verticalVelocity > 0f) ? gravity * 2.5f : gravity;
                verticalVelocity += appliedGravity * Time.deltaTime;
                verticalVelocity = Mathf.Max(verticalVelocity, maxFallSpeed);
            }
        }

        private void UpdateJump()
        {
            bool canJump = coyoteTimeCounter > 0f && jumpBufferCounter > 0f && verticalVelocity <= 0f;

            if (canJump)
            {
                verticalVelocity = jumpForce;
                coyoteTimeCounter = 0f;
                jumpBufferCounter = 0f;
                jumpHeld = true;

                if (animator != null)
                {
                    animator.SetTrigger(AnimJump);
                }
            }
        }

        private void CalculateMovement()
        {
            if (itemHandler != null && itemHandler.IsPlacementActive)
            {
                itemHandler.MovePlacement(movementInput);
                targetMovementVelocity = Vector3.zero;
                currentMovementVelocity = Vector3.MoveTowards(
                    currentMovementVelocity, Vector3.zero, deceleration * Time.deltaTime);
                currentSpeed = currentMovementVelocity.magnitude;
                return;
            }


            moveAmount = Mathf.Clamp01(Mathf.Abs(movementInput.x) + Mathf.Abs(movementInput.y));

            float targetSpeed = 0f;
            if (moveAmount > 0f)
            {
                if (sprintInput && moveAmount > 0.5f)
                    targetSpeed = sprintSpeed;
                else if (moveAmount > 0.5f)
                    targetSpeed = runSpeed;
                else
                    targetSpeed = walkSpeed;
            }

            Vector3 moveDirection = cameraReference.forward * movementInput.y + cameraReference.right * movementInput.x;
            moveDirection.y = 0f;
            moveDirection.Normalize();
            flatMoveDirection = moveDirection;

            targetMovementVelocity = moveDirection * targetSpeed;

            float accelRate = (targetMovementVelocity.sqrMagnitude > 0.01f) ? acceleration : deceleration;
            if (!isGrounded) accelRate *= airControlMultiplier;
            currentMovementVelocity = Vector3.MoveTowards(currentMovementVelocity, targetMovementVelocity, accelRate * Time.deltaTime);

            if (isOnSlope && verticalVelocity <= 0f)
            {
                currentMovementVelocity = Vector3.ProjectOnPlane(currentMovementVelocity, slopeHit.normal);
            }

            currentSpeed = currentMovementVelocity.magnitude;
        }

        private void HandleRotation()
        {
            if (flatMoveDirection.sqrMagnitude < 0.01f) return;

            Quaternion targetRotation = Quaternion.LookRotation(flatMoveDirection);
            float currentRotSpeed = isGrounded ? rotationSpeed : rotationSpeed * 0.5f;
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, currentRotSpeed * Time.deltaTime);
        }

        private void ApplyFinalMovement()
        {
            slopeSlideVelocity = Vector3.zero;
            if (isGrounded)
            {
                if (Physics.Raycast(groundCheck.position, Vector3.down, out RaycastHit steepHit, groundCheckRadius + 0.5f, groundMask))
                {
                    float angle = Vector3.Angle(steepHit.normal, Vector3.up);
                    if (angle > maxSlopeAngle)
                        slopeSlideVelocity = Vector3.ProjectOnPlane(Vector3.down * slideSpeed, steepHit.normal);
                }
            }

            Vector3 finalVelocity = currentMovementVelocity + slopeSlideVelocity + Vector3.up * verticalVelocity;
            characterController.Move(finalVelocity * Time.deltaTime);
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;

            float animMoveAmount = Mathf.Lerp(0f, sprintInput ? 1.5f : 1f, moveAmount);
            animator.SetFloat(AnimMoveY, animMoveAmount, 0.1f, Time.deltaTime);
            animator.SetFloat(AnimMoveX, 0f);
            animator.SetBool(AnimIsGrounded, isGrounded);
        }

        #endregion

        #region Events

        private void OnLanded()
        {
            if (animator != null)
            {
                animator.ResetTrigger(AnimJump);
            }
        }

        #endregion

        #region Input Callbacks

        public void OnMoveInput(InputAction.CallbackContext context)
        {
            if (IsPossessed)
            {
                movementInput = context.ReadValue<Vector2>();
            }
        }

        public void OnSprintInput(InputAction.CallbackContext context)
        {
            if (IsPossessed)
            {
                sprintInput = context.performed;
            }
        }

        public void OnJumpInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;

            if (context.performed)
            {
                jumpInputPressed = true;
            }
            if (context.canceled)
            {
                jumpHeld = false;
            }
        }

        public void OnInteractedInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;

            if (context.performed)
            {
                itemHandler?.TryInteract();
            }
        }

        public void OnCancelInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
                itemHandler?.TryCancelPlacement();
        }

        public void OnRotatePlacementInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
                itemHandler?.RotatePlacement(context.ReadValue<float>());
        }

        public void OnPlacementDistanceInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
        }

        public void OnTeleportInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed && teleportPosition != null)
            {
                characterController.enabled = false;
                transform.SetPositionAndRotation(teleportPosition.position, transform.rotation);
                characterController.enabled = true;
                verticalVelocity = 0f;
            }
        }

        #endregion

        #region Gizmos

        void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        #endregion
    }
}