using UnityEngine;
using UnityEngine.InputSystem;

namespace SSB
{
    public class BotController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float runSpeed = 8f;
        [SerializeField] private float acceleration = 50f;
        [SerializeField] private float deceleration = 60f;
        [SerializeField] private float rotationSpeed = 15f;

        [Header("Gravity & Jump")]
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float maxFallSpeed = -40f;
        [SerializeField] private float groundedDownForce = -2f;
        [SerializeField] private float jumpForce = 10f;
        [SerializeField] private float variableJumpMultiplier = 0.5f;

        [Header("Ground Check")]
        [SerializeField] private float groundCheckRadius = 0.35f;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private Transform groundCheck;

        [Header("Hazard & Respawn")]
        [SerializeField] private LayerMask hazardMask;
        [SerializeField] private float requiredSafeTime = 1.0f; // Seconds on ground before saving spot
        [SerializeField] private float respawnHeightOffset = 1.0f; // Prevents clipping into the floor

        [Header("Physics Push")]
        [SerializeField] private float pushForce = 50f;
        [SerializeField] private float playerWeight = 700f;

        [Header("References")]
        [SerializeField] private Transform cameraReference;
        [SerializeField] private Transform teleportPosition;

        [Header("Debug")]
        [SerializeField] private bool isGrounded;
        [SerializeField] private float currentSpeed;

        public bool IsPossessed;

        private static readonly int AnimMoveY = Animator.StringToHash("moveY");
        private static readonly int AnimIsGrounded = Animator.StringToHash("isGrounded");
        private static readonly int AnimJump = Animator.StringToHash("jump");

        private Vector2 movementInput;
        private bool jumpInputPressed;
        private bool isJumping;

        private float verticalVelocity;
        private float moveAmount;

        private Vector3 currentMovementVelocity;
        private Vector3 targetMovementVelocity;
        private Vector3 flatMoveDirection;

        private Vector3 lastSafePosition;
        private float safeGroundedTimer;

        private BotManager _botManager;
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

            lastSafePosition = transform.position;
        }

        void Update()
        {
            isGrounded = CheckGrounded();

            if (isGrounded && isJumping)
                isJumping = false;

            UpdateSafePosition();
            UpdateGravity();

            if (IsPossessed)
            {
                UpdateJump();
                CalculateMovement();
                HandleRotation();
            }
            else
            {
                moveAmount = 0f;
                flatMoveDirection = Vector3.zero;
                currentMovementVelocity = Vector3.MoveTowards(currentMovementVelocity, Vector3.zero, deceleration * Time.deltaTime);
            }

            ApplyFinalMovement();
            UpdateAnimator();
        }

        // --- NEW: Trigger-Based Hazard Detection ---
        private void OnTriggerEnter(Collider other)
        {
            // Check if the object we collided with is in the hazard mask
            if (((1 << other.gameObject.layer) & hazardMask) != 0)
            {
                RespawnAtSafePosition();
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Rigidbody hitRb = hit.collider.attachedRigidbody;

            // Also check for hazards here, just in case the hazard is solid and not a trigger
            if (((1 << hit.gameObject.layer) & hazardMask) != 0)
            {
                RespawnAtSafePosition();
                return;
            }

            if (hitRb == null || hitRb.isKinematic) return;

            if (hit.moveDirection.y < -0.3f)
            {
                float maxAngularSpeed = 3f;
                float maxLinearSpeed = 5f;

                hitRb.AddForceAtPosition(Vector3.down * playerWeight, hit.point, ForceMode.Force);

                if (hitRb.linearVelocity.magnitude > maxLinearSpeed)
                    hitRb.linearVelocity = hitRb.linearVelocity.normalized * maxLinearSpeed;

                if (hitRb.angularVelocity.magnitude > maxAngularSpeed)
                    hitRb.angularVelocity = hitRb.angularVelocity.normalized * maxAngularSpeed;
            }
            else
            {
                Vector3 pushDir = hit.moveDirection;
                pushDir.y = 0f;
                hitRb.AddForceAtPosition(pushDir * pushForce * Time.deltaTime, hit.point, ForceMode.Force);
            }
        }

        #region Core Systems

        private bool CheckGrounded()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(
                groundCheck.position, groundCheckRadius, groundHitColliders, groundMask);
            return hitCount > 0 || characterController.isGrounded;
        }

        // --- NEW: Time-Gated Safe Position Saving ---
        private void UpdateSafePosition()
        {
            if (isGrounded && !isJumping)
            {
                safeGroundedTimer += Time.deltaTime;
                if (safeGroundedTimer >= requiredSafeTime)
                {
                    lastSafePosition = transform.position;
                    // Cap the timer so it doesn't count up forever
                    safeGroundedTimer = requiredSafeTime;
                }
            }
            else
            {
                // Reset the timer the moment they leave the ground
                safeGroundedTimer = 0f;
            }
        }

        // --- NEW: Clean Respawn Logic ---
        private void RespawnAtSafePosition()
        {
            characterController.enabled = false;
            // Add a slight height offset so the player drops slightly onto the floor
            transform.position = lastSafePosition + (Vector3.up * respawnHeightOffset);
            characterController.enabled = true;

            verticalVelocity = 0f;
            currentMovementVelocity = Vector3.zero;
            safeGroundedTimer = 0f;
        }

        private void UpdateGravity()
        {
            if (isGrounded && verticalVelocity < 0f)
                verticalVelocity = groundedDownForce;
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
                verticalVelocity = Mathf.Max(verticalVelocity, maxFallSpeed);
            }
        }

        private void UpdateJump()
        {
            if (!jumpInputPressed) return;
            jumpInputPressed = false;

            if (isGrounded && !isJumping)
            {
                isJumping = true;
                verticalVelocity = jumpForce;
                if (animator != null)
                    animator.SetTrigger(AnimJump);
            }
        }

        private void CalculateMovement()
        {
            moveAmount = movementInput.magnitude;

            float targetSpeed = 0f;
            if (moveAmount > 0.01f)
                targetSpeed = moveAmount > 0.5f ? runSpeed : walkSpeed;

            Vector3 moveDirection = cameraReference.forward * movementInput.y + cameraReference.right * movementInput.x;
            moveDirection.y = 0f;

            if (moveDirection != Vector3.zero)
                moveDirection.Normalize();

            flatMoveDirection = moveDirection;

            targetMovementVelocity = moveDirection * targetSpeed;

            float accelRate = (targetMovementVelocity.sqrMagnitude > 0.01f) ? acceleration : deceleration;
            currentMovementVelocity = Vector3.MoveTowards(currentMovementVelocity, targetMovementVelocity, accelRate * Time.deltaTime);

            currentSpeed = currentMovementVelocity.magnitude;
        }

        private void HandleRotation()
        {
            if (flatMoveDirection.sqrMagnitude < 0.01f) return;

            Quaternion targetRotation = Quaternion.LookRotation(flatMoveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        private void ApplyFinalMovement()
        {
            Vector3 finalVelocity = currentMovementVelocity + Vector3.up * verticalVelocity;
            characterController.Move(finalVelocity * Time.deltaTime);
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;

            animator.SetFloat(AnimMoveY, moveAmount, 0.1f, Time.deltaTime);
            animator.SetBool(AnimIsGrounded, isGrounded);
        }

        #endregion

        #region Input Callbacks

        public void OnMoveInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            movementInput = context.ReadValue<Vector2>();
        }

        public void OnJumpInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
            {
                jumpInputPressed = true;
            }
            if (context.canceled && isJumping && verticalVelocity > 0f)
            {
                verticalVelocity *= variableJumpMultiplier;
            }
        }

        public void OnInteractInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
                itemHandler?.TryInteract();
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

        #region Set Functions

        public void SetBotManager(BotManager botManager) => _botManager = botManager;

        #endregion

        #region Get Methods

        public BotManager GetBotManager() => _botManager;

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