using TMPro;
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

        [Header("Air Control")]
        [SerializeField] private float airControlMultiplier = 0.3f;
        [SerializeField] private float airSpeedMultiplier = 0.6f;

        [Header("Ground Check")]
        [SerializeField] private float groundCheckRadius = 0.35f;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private LayerMask itemMask;
        [SerializeField] private Transform groundCheck;

        [Header("Animation")]
        [SerializeField] private int carryLayerIndex = 1;
        [SerializeField] private float carryLayerBlendSpeed = 5f;

        [Header("Hazard & Respawn")]
        [SerializeField] private LayerMask hazardMask;
        [SerializeField] private LayerMask checkpointMask;
        [SerializeField] private float hazardPanelShowTime = 1.0f;
        [SerializeField] private float respawnHeightOffset = 1.0f;

        [Header("References")]
        [SerializeField] private Transform cameraReference;
        [SerializeField] private Outline passOutline;
        [SerializeField] private Transform teleportPosition;

        [Header("SoundEffects")]
        [SerializeField] private AudioClip jumpSoundEffect;

        [Header("UI")]
        [SerializeField] private TextMeshProUGUI chestNumberText;

        [Header("Debug")]
        [SerializeField] private bool isGrounded;
        [SerializeField] private float currentSpeed;

        public bool IsPossessed;
        public PlayerItemHandler ItemHandler => itemHandler;
        public Outline PassOutline => passOutline;

        private static readonly int AnimMoveY = Animator.StringToHash("moveY");
        private static readonly int AnimIsGrounded = Animator.StringToHash("isGrounded");
        private static readonly int AnimJump = Animator.StringToHash("jump");

        private BotInput _currentInput;
        private BotInput _pendingInput;
        private CountdownTimer _hazardPanelTimer;
        private bool _isHazardPanelActive;

        private bool isJumping;
        private float verticalVelocity;
        private float moveAmount;
        private Vector3 currentMovementVelocity;
        private Vector3 targetMovementVelocity;
        private Vector3 flatMoveDirection;
        private Vector3 lastSafePosition;

        private BotManager _botManager;
        private CharacterController characterController;
        private Animator animator;
        private AudioSource audioSource;
        private PlayerItemHandler itemHandler;
        private GameContext gameContext;

        private Collider[] groundHitColliders = new Collider[4];
        private Collider[] itemHitColliders = new Collider[4];

        #region Unity Callbacks

        private void Awake()
        {
            itemHandler = GetComponent<PlayerItemHandler>();
            characterController = GetComponent<CharacterController>();
            animator = GetComponent<Animator>();
            audioSource = GetComponentInChildren<AudioSource>();

            if (passOutline == null) passOutline = GetComponent<Outline>();

            itemHandler.OnItemPickedUp += HandleItemPickedUp;
            itemHandler.OnItemPlaced += HandleItemPlaced;

            itemHandler.OnPlaceTargetChanged += HandlePlaceTargetChanged;

            itemHandler.OnPassTargetFound += HandlePassTargetFound;
            itemHandler.OnPassTargetLost += HandlePassTargetLost;
        }

        private void OnDestroy()
        {
            itemHandler.OnItemPickedUp -= HandleItemPickedUp;
            itemHandler.OnItemPlaced -= HandleItemPlaced;

            itemHandler.OnPlaceTargetChanged -= HandlePlaceTargetChanged;

            itemHandler.OnPassTargetFound -= HandlePassTargetFound;
            itemHandler.OnPassTargetLost -= HandlePassTargetLost;
        }

        private void Start()
        {
            gameContext = GameContext.Instance;

            if (cameraReference == null)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null) cameraReference = mainCam.transform;
            }

            lastSafePosition = transform.position;

            isGrounded = CheckGrounded();

            if (animator != null)
            {
                animator.SetBool(AnimIsGrounded, isGrounded);
            }
        }

        private void Update()
        {
            Simulate(Time.deltaTime);
            UpdateAnimator();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (((1 << other.gameObject.layer) & hazardMask) != 0)
            {
                RespawnAtSafePosition();
            }
            else if (((1 << other.gameObject.layer) & checkpointMask) != 0)
            {
                lastSafePosition = transform.position;
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (((1 << hit.gameObject.layer) & hazardMask) != 0)
            {
                RespawnAtSafePosition();
                return;
            }
            else if (((1 << hit.gameObject.layer) & checkpointMask) != 0)
            {
                lastSafePosition = transform.position;
            }
        }

        #endregion

        #region Simulation

        public void Simulate(float deltaTime)
        {
            _currentInput = _pendingInput;

            _pendingInput.JumpPressed = false;
            _pendingInput.TryPickUp = false;
            _pendingInput.TryPlace = false;
            _pendingInput.PassItemPressed = false;
            _pendingInput.HintPressed = false;
            _pendingInput.TeleportPressed = false;

            // OPTIMIZATION: Stationary, unpossessed bots skip heavy ground sweeps and CC movement
            bool isRestingUnpossessed = !IsPossessed && isGrounded && currentMovementVelocity.sqrMagnitude < 0.001f;

            if (!isRestingUnpossessed)
            {
                isGrounded = CheckGrounded();

                if (isGrounded && isJumping)
                    isJumping = false;

                UpdateGravity(deltaTime);
            }

            if (IsPossessed)
            {
                CalculateMovement(deltaTime);
                HandleRotation(deltaTime);
                ProcessActions();
                ApplyFinalMovement(deltaTime);
            }
            else
            {
                _pendingInput.Movement = Vector2.zero;
                moveAmount = 0f;
                flatMoveDirection = Vector3.zero;

                if (currentMovementVelocity.sqrMagnitude > 0.001f)
                {
                    currentMovementVelocity = Vector3.MoveTowards(
                        currentMovementVelocity, Vector3.zero, deceleration * deltaTime);
                    ApplyFinalMovement(deltaTime);
                }
                else if (!isGrounded)
                {
                    // Keep applying gravity/movement until they hit the floor
                    ApplyFinalMovement(deltaTime);
                }
            }

            if (_isHazardPanelActive)
            {
                UpdateHazardPanel(deltaTime);
            }
        }

        private void ProcessActions()
        {
            if (_currentInput.JumpPressed && isGrounded && !isJumping)
            {
                isJumping = true;
                verticalVelocity = jumpForce;
                if (animator != null) animator.SetTrigger(AnimJump);
                if (audioSource != null)
                {
                    audioSource.clip = jumpSoundEffect;
                    audioSource.Play();
                }
            }

            if (_currentInput.TryPickUp) itemHandler?.TryPickupOrDrop();
            if (_currentInput.TryPlace) itemHandler?.TryPlaceItem();
            if (_currentInput.PassItemPressed) itemHandler?.TryPassItem();
            if (_currentInput.HintPressed) gameContext.HintSystem.UseHint();

            if (_currentInput.TeleportPressed && teleportPosition != null)
            {
                characterController.enabled = false;
                transform.SetPositionAndRotation(teleportPosition.position, transform.rotation);
                characterController.enabled = true;
                verticalVelocity = 0f;
            }
        }

        #endregion

        #region Movement & Physics

        private bool CheckGrounded()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(
                groundCheck.position, groundCheckRadius, groundHitColliders, groundMask);

            return hitCount > 0 || characterController.isGrounded;
        }

        private void UpdateGravity(float deltaTime)
        {
            if (isGrounded && verticalVelocity < 0.01f)
            {
                verticalVelocity = groundedDownForce;
            }
            else
            {
                verticalVelocity += gravity * deltaTime;
                verticalVelocity = Mathf.Max(verticalVelocity, maxFallSpeed);
            }
        }

        private void CalculateMovement(float deltaTime)
        {
            if (cameraReference == null)
            {
                if (Camera.main != null) cameraReference = Camera.main.transform;
                else { currentMovementVelocity = Vector3.zero; return; }
            }

            moveAmount = _currentInput.Movement.magnitude;

            float targetSpeed = 0f;
            if (moveAmount > 0.01f)
                targetSpeed = moveAmount > 0.5f ? runSpeed : walkSpeed;

            if (!isGrounded)
                targetSpeed *= airSpeedMultiplier;

            Vector3 moveDirection = cameraReference.forward * _currentInput.Movement.y
                                  + cameraReference.right * _currentInput.Movement.x;
            moveDirection.y = 0f;

            if (moveDirection.sqrMagnitude > 0.001f)
                moveDirection.Normalize();

            flatMoveDirection = moveDirection;
            targetMovementVelocity = moveDirection * targetSpeed;

            float accelRate = (targetMovementVelocity.sqrMagnitude > 0.01f) ? acceleration : deceleration;

            if (!isGrounded)
                accelRate *= airControlMultiplier;

            currentMovementVelocity = Vector3.MoveTowards(
                currentMovementVelocity, targetMovementVelocity, accelRate * deltaTime);

            currentSpeed = currentMovementVelocity.magnitude;
        }

        private void HandleRotation(float deltaTime)
        {
            if (flatMoveDirection.sqrMagnitude < 0.01f) return;

            Quaternion targetRotation = Quaternion.LookRotation(flatMoveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * deltaTime);
        }

        private void ApplyFinalMovement(float deltaTime)
        {
            Vector3 finalVelocity = currentMovementVelocity + Vector3.up * verticalVelocity;
            characterController.Move(finalVelocity * deltaTime);
        }

        #endregion

        #region Hazard & Respawn

        private void RespawnAtSafePosition()
        {
            _hazardPanelTimer.Start(hazardPanelShowTime);
            _isHazardPanelActive = true;
            if (_botManager != null) _botManager.ShowHazardTouchedPanel(true);

            characterController.enabled = false;
            transform.position = lastSafePosition + Vector3.up * respawnHeightOffset;
            characterController.enabled = true;

            verticalVelocity = 0f;
            currentMovementVelocity = Vector3.zero;
        }

        public void ResetSafePosition()
        {
            lastSafePosition = transform.position;
        }

        private void UpdateHazardPanel(float deltaTime)
        {
            _hazardPanelTimer.Tick(deltaTime);
            if (_hazardPanelTimer.JustFinished)
            {
                _isHazardPanelActive = false;
                if (_botManager != null) _botManager.ShowHazardTouchedPanel(false);
            }
        }

        #endregion

        #region Handle Events

        private void HandleItemPickedUp(ItemBase item)
        {
            if (!IsPossessed) return;
            _botManager?.SetPickupItemText("Drop");
        }

        private void HandleItemPlaced(ItemBase item)
        {
            if (!IsPossessed) return;
            _botManager?.SetPickupItemText("Pick Up");
        }

        private void HandlePlaceTargetChanged(bool hasTarget)
        {
            if (!IsPossessed) return;
        }

        private void HandlePassTargetFound(BotController target)
        {
            _botManager?.TogglePassItemButton(true);
        }

        private void HandlePassTargetLost(BotController target)
        {
            _botManager?.TogglePassItemButton(false);
        }

        #endregion

        #region Animation

        private void UpdateAnimator()
        {
            if (animator == null) return;

            animator.SetFloat(AnimMoveY, moveAmount, 0.1f, Time.deltaTime);
            animator.SetBool(AnimIsGrounded, isGrounded);

            float targetWeight = (itemHandler != null && itemHandler.HasItem) ? 1f : 0f;
            float currentWeight = animator.GetLayerWeight(carryLayerIndex);

            if (Mathf.Abs(currentWeight - targetWeight) > 0.001f)
            {
                float newWeight = Mathf.MoveTowards(currentWeight, targetWeight, carryLayerBlendSpeed * Time.deltaTime);
                animator.SetLayerWeight(carryLayerIndex, newWeight);
            }
        }

        #endregion

        #region Input Callbacks

        public void OnMoveInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            _pendingInput.Movement = context.ReadValue<Vector2>();
        }

        public void OnJumpInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
                _pendingInput.JumpPressed = true;
        }

        public void OnItemPickUp(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
                _pendingInput.TryPickUp = true;
        }

        public void OnItemPlace(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
                _pendingInput.TryPlace = true;
        }

        public void OnItemPassInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
                _pendingInput.PassItemPressed = true;
        }

        public void OnHintInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
                _pendingInput.HintPressed = true;
        }

        public void OnTeleportInput(InputAction.CallbackContext context)
        {
            if (!IsPossessed) return;
            if (context.performed)
                _pendingInput.TeleportPressed = true;
        }

        #endregion

        #region Public API

        public void SetBotManager(BotManager botManager) => _botManager = botManager;
        public void SetChestNumber(int number) => chestNumberText.text = number.ToString();
        public BotManager GetBotManager() => _botManager;

        public void RefreshUI()
        {
            if (itemHandler.HasItem)
            {
                _botManager?.SetPickupItemText("Drop");
            }
            else
            {
                _botManager?.SetPickupItemText("Pick Up");
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        #endregion
    }
}