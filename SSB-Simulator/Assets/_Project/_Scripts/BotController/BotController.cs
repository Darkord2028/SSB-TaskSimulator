using UnityEngine;
using UnityEngine.InputSystem;

namespace Charcter
{
    [RequireComponent(typeof(CharacterController), typeof(Animator))]
    public class BotController : MonoBehaviour
    {
        #region Configuration

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float runSpeed = 8f;
        [SerializeField] private float acceleration = 50f;
        [SerializeField] private float deceleration = 60f;
        [SerializeField] private float rotationSpeed = 15f;
        [SerializeField, Range(0f, 1f)] private float airControl = 0.6f;

        [Header("Gravity")]
        [SerializeField] private float gravity = -25f;
        [SerializeField] private float maxFallSpeed = -40f;

        [Header("Grounding & Slopes")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private float groundCheckRadius = 0.3f;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private float maxSlopeAngle = 45f;
        [SerializeField] private float slopeSlideSpeed = 5f;

        [Header("References")]
        [SerializeField] private Transform cameraReference;
        [SerializeField] private Transform teleportPosition;

        #endregion

        #region Variables

        private CharacterController _controller;
        private Animator _animator;

        private Vector2 _movementInput;
        private Vector3 _currentVelocity;
        private float _verticalVelocity;

        private bool _isGrounded;

        // Animation Hashes
        private static readonly int AnimMoveY = Animator.StringToHash("moveY");
        private static readonly int AnimMoveX = Animator.StringToHash("moveX");

        // Get Variables
        public bool IsPossessed;

        #endregion

        #region Unity Callbacks

        private void Start()
        {
            _controller = GetComponent<CharacterController>();
            _animator = GetComponent<Animator>();

            cameraReference = Camera.main.transform;
        }

        private void Update()
        {
            if (!IsPossessed)
            {
                _movementInput = Vector2.zero;
            }

            CheckGroundedState();

            CalculateHorizontalMovement();
            ApplyGravity();

            MoveCharacter();
            UpdateAnimations();
        }

        #endregion

        #region Core Logic

        private void CheckGroundedState()
        {
            if (_verticalVelocity > 0f)
            {
                _isGrounded = false;
                return;
            }

            _isGrounded = Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundMask);
        }

        private void CalculateHorizontalMovement()
        {
            float moveInputMagnitude = Mathf.Clamp01(Mathf.Abs(_movementInput.x) + Mathf.Abs(_movementInput.y));
            float targetSpeed = (moveInputMagnitude > 0.5f) ? runSpeed : (moveInputMagnitude > 0f ? walkSpeed : 0f);

            Vector3 moveDir = Vector3.zero;
            if (cameraReference != null)
            {
                moveDir = cameraReference.forward * _movementInput.y + cameraReference.right * _movementInput.x;
                moveDir.y = 0f;
                moveDir.Normalize();
            }

            Vector3 targetVelocity = moveDir * targetSpeed;
            float currentControl = _isGrounded ? 1f : airControl;
            float accelRate = (targetVelocity.sqrMagnitude > 0.01f ? acceleration : deceleration) * currentControl;

            _currentVelocity = Vector3.MoveTowards(_currentVelocity, targetVelocity, accelRate * Time.deltaTime);

            if (moveDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir), rotationSpeed * Time.deltaTime);
            }
        }

        private void ApplyGravity()
        {
            if (_isGrounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += gravity * Time.deltaTime;
                if (_verticalVelocity < maxFallSpeed)
                {
                    _verticalVelocity = maxFallSpeed;
                }
            }
        }

        private void MoveCharacter()
        {
            Vector3 finalVelocity = _currentVelocity;

            if (_isGrounded)
            {
                if (Physics.Raycast(groundCheck.position, Vector3.down, out RaycastHit hit, groundCheckRadius + 0.5f, groundMask))
                {
                    float angle = Vector3.Angle(hit.normal, Vector3.up);
                    if (angle > maxSlopeAngle)
                    {
                        Vector3 slideDirection = Vector3.ProjectOnPlane(Vector3.down, hit.normal).normalized;
                        finalVelocity += slideDirection * slopeSlideSpeed;
                    }
                }
            }

            finalVelocity.y = _verticalVelocity;
            _controller.Move(finalVelocity * Time.deltaTime);
        }

        private void UpdateAnimations()
        {
            float moveMagnitude = Mathf.Clamp01(Mathf.Abs(_movementInput.x) + Mathf.Abs(_movementInput.y));
            float targetAnimValue = Mathf.Lerp(0f, 1f, moveMagnitude);

            _animator.SetFloat(AnimMoveY, targetAnimValue, 0.1f, Time.deltaTime);
            _animator.SetFloat(AnimMoveX, 0f);
        }

        #endregion

        #region Input Callbacks

        public void OnMoveInput(InputAction.CallbackContext context)
        {
            if (IsPossessed)
            {
                _movementInput = context.ReadValue<Vector2>();
            }
        }

        public void OnTeleportInput(InputAction.CallbackContext context)
        {
            if (context.performed && teleportPosition != null)
            {
                _controller.enabled = false;
                transform.SetPositionAndRotation(teleportPosition.position, transform.rotation);
                _controller.enabled = true;

                _verticalVelocity = 0f;
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = _isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        #endregion
    }
}