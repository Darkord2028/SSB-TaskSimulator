using System;
using UnityEngine;
using UnityEngine.Events;
using SSB;

public class PlayerItemHandler : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private float interactRadius = 2f;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private LayerMask itemMask;
    [SerializeField] private LayerMask placePointMask;
    [SerializeField] private int maxHitsToDetect = 10;

    [Header("Drop Config")]
    [SerializeField] private float dropForwardOffset = 1f;
    [SerializeField] private float dropUpOffset = 1.5f;
    [SerializeField] private float dropRayLength = 5f;
    [SerializeField] private LayerMask blockMask;

    [Header("Item Passing")]
    [SerializeField] private LayerMask playerMask;
    [SerializeField] private Transform itemCheckPosition;
    [SerializeField] private Transform chestPosition;
    [SerializeField] private float passRange = 2f;
    [SerializeField] private int passRayCount = 4;
    [SerializeField] private float passArcAngle = 60f;

    [Header("References")]
    [SerializeField] private Transform holdPoint;

    [Header("Events")]
    [SerializeField] private UnityEvent OnCorrectPlacement;
    [SerializeField] private UnityEvent OnWrongPlacement;

    public ItemBase HeldItem { get; private set; }
    public bool HasItem => HeldItem != null;

    public event Action<ItemBase> OnItemPickedUp;
    public event Action<ItemBase> OnItemPlaced;

    public event Action<bool> OnPlaceTargetChanged;
    public bool HasPlaceTarget => _currentTargetPlacePoint != null;

    public event Action<BotController> OnPassTargetFound;
    public event Action<BotController> OnPassTargetLost;

    private BotController _botController;
    private ItemBase _currentTargetItem;
    private ItemPlacePoint _currentTargetPlacePoint;
    private BotController _currentTargetPlayer;
    private Collider[] _hitColliders;
    private RaycastHit[] _passHits = new RaycastHit[4];

    private CountdownTimer _wrongPlacementTimer;
    private ItemBase _pendingReturnItem;
    private ItemPlacePoint _pendingReturnPoint;

    private float _detectInterval = 0.1f;
    private float _detectTimer;

    #region Unity Callbacks

    private void Awake()
    {
        _hitColliders = new Collider[maxHitsToDetect];
        _botController = GetComponent<BotController>();
    }

    private void Update()
    {
        UpdateReturnTimer();

        _detectTimer += Time.deltaTime;
        if (_detectTimer < _detectInterval) return;
        _detectTimer = 0f;

        if (!HasItem)
        {
            if (_botController.IsPossessed)
            {
                UpdatePickupTarget();
            }

            if (_currentTargetPlayer?.PassOutline != null)
            {
                _currentTargetPlayer.PassOutline.enabled = false;
                OnPassTargetLost?.Invoke(_currentTargetPlayer);
                _currentTargetPlayer = null;
            }

            if (_currentTargetPlacePoint != null)
            {
                _currentTargetPlacePoint.SetHighlight(false);
                _currentTargetPlacePoint = null;
            }
        }
        else
        {
            if (_botController.IsPossessed)
            {
                UpdatePlacePointTarget();
                UpdatePassTarget();
            }

            if (_currentTargetItem != null)
            {
                SetOutline(_currentTargetItem, false);
                _currentTargetItem = null;
            }
        }
    }

    #endregion

    #region Target Detection

    private void UpdatePickupTarget()
    {
        ItemBase bestItem = null;
        float highestDot = -1f;

        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, interactRadius, _hitColliders, itemMask);

        if (hitCount > 0)
        {
            Vector3 playerPos = transform.position;
            Vector3 playerForward = transform.forward;
            playerForward.y = 0;
            playerForward.Normalize();

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _hitColliders[i];
                ItemBase item = hit.attachedRigidbody != null
                    ? hit.attachedRigidbody.GetComponent<ItemBase>()
                    : hit.GetComponentInParent<ItemBase>();

                if (item != null && item.CanPickUp)
                {
                    Vector3 dirToItem = item.transform.position - playerPos;
                    dirToItem.y = 0;
                    dirToItem.Normalize();

                    float dot = Vector3.Dot(playerForward, dirToItem);
                    if (dot > 0f && dot > highestDot)
                    {
                        highestDot = dot;
                        bestItem = item;
                    }
                }
            }
        }

        if (bestItem != _currentTargetItem)
        {
            if (_currentTargetItem != null)
            {
                SetOutline(_currentTargetItem, false);
            }

            _currentTargetItem = bestItem;

            if (_currentTargetItem != null)
            {
                SetOutline(_currentTargetItem, true);
                
            }
        }
    }

    private void UpdatePlacePointTarget()
    {
        ItemPlacePoint bestPoint = null;
        float highestDot = -1f;

        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, interactRadius, _hitColliders, placePointMask);

        if (hitCount > 0)
        {
            Vector3 playerPos = transform.position;
            Vector3 playerForward = transform.forward;
            playerForward.y = 0;
            playerForward.Normalize();

            for (int i = 0; i < hitCount; i++)
            {
                ItemPlacePoint placePoint = _hitColliders[i].GetComponent<ItemPlacePoint>();
                if (placePoint == null || placePoint.IsOccupied || placePoint.ItemType != HeldItem.Type) continue;
                if (!placePoint.PrerequisitesMet) continue;

                Vector3 dirToPoint = placePoint.transform.position - playerPos;
                dirToPoint.y = 0;
                dirToPoint.Normalize();

                float dot = Vector3.Dot(playerForward, dirToPoint);
                if (dot > 0f && dot > highestDot)
                {
                    highestDot = dot;
                    bestPoint = placePoint;
                }
            }
        }

        if (bestPoint != _currentTargetPlacePoint)
        {
            if (_currentTargetPlacePoint != null)
                _currentTargetPlacePoint.SetHighlight(false);

            _currentTargetPlacePoint = bestPoint;

            if (_currentTargetPlacePoint != null)
            {
                _currentTargetPlacePoint.SetHighlight(true);
                OnPlaceTargetChanged?.Invoke(true);
            }
            else
            {
                OnPlaceTargetChanged?.Invoke(false);
            }
        }
    }

    private void UpdatePassTarget()
    {
        BotController bestPlayer = null;

        Vector3 rayOrigin = itemCheckPosition != null ? itemCheckPosition.position : transform.position + Vector3.up * 0.5f;
        Vector3 rayForward = itemCheckPosition != null ? itemCheckPosition.forward : transform.forward;

        float angleStep = passArcAngle / (passRayCount - 1);
        float startAngle = -passArcAngle * 0.5f;

        for (int i = 0; i < passRayCount; i++)
        {
            float angle = startAngle + angleStep * i;
            Vector3 rayDir = Quaternion.Euler(0f, angle, 0f) * rayForward;

            int hitCount = Physics.RaycastNonAlloc(rayOrigin, rayDir, _passHits, passRange, playerMask);

            for (int j = 0; j < hitCount; j++)
            {
                BotController bot = _passHits[j].collider.GetComponent<BotController>();
                if (bot == null || bot == _botController) continue;

                bestPlayer = bot;
                break;
            }

            if (bestPlayer != null) break;
        }

        if (bestPlayer != _currentTargetPlayer)
        {
            if (_currentTargetPlayer?.PassOutline != null)
            {
                _currentTargetPlayer.PassOutline.enabled = false;
                OnPassTargetLost?.Invoke(_currentTargetPlayer);
            }

            _currentTargetPlayer = bestPlayer;

            if (_currentTargetPlayer?.PassOutline != null)
            {
                _currentTargetPlayer.PassOutline.enabled = true;
                OnPassTargetFound?.Invoke(_currentTargetPlayer);
            }
        }
    }

    #endregion

    #region Interact Actions

    public void TryInteract()
    {
        if (HasItem) PlaceItem();
        else TryPickup();
    }

    private void TryPickup()
    {
        if (_currentTargetItem == null || !_currentTargetItem.CanPickUp) return;

        HeldItem = _currentTargetItem;
        SetOutline(HeldItem, false);
        _currentTargetItem = null;

        HeldItem.OnPickedUp(holdPoint);
        OnItemPickedUp?.Invoke(HeldItem);
    }

    private void PlaceItem()
    {
        HeldItem.transform.SetParent(null);
        ItemBase placedItem = HeldItem;
        ItemPlacePoint pointToAssign = _currentTargetPlacePoint;

        if (_currentTargetPlacePoint != null)
        {
            placedItem.transform.position = _currentTargetPlacePoint.transform.position;
            placedItem.transform.rotation = _currentTargetPlacePoint.transform.rotation;

            _currentTargetPlacePoint.Occupy();
            _currentTargetPlacePoint.SetHighlight(false);
            _currentTargetPlacePoint = null;
            OnPlaceTargetChanged?.Invoke(false);

            placedItem.OnPlaced(pointToAssign);

            if (pointToAssign.IsCorrectPlacement)
            {
                OnCorrectPlacement?.Invoke();
            }
            else
            {
                OnWrongPlacement?.Invoke();
                StartReturnItemToPlayer(placedItem, pointToAssign);
                HeldItem = null;
                return;
            }
        }
        else
        {
            Vector3 rayOrigin = chestPosition.position
                  + transform.forward * dropForwardOffset
                  + Vector3.up * dropUpOffset;

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit blockHit, dropRayLength, blockMask))
            {
                placedItem.transform.SetParent(holdPoint);
                placedItem.transform.localPosition = Vector3.zero;
                placedItem.transform.localRotation = Quaternion.identity;
                return;
            }

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, dropRayLength, groundMask))
            {
                Vector3 dropPos = hit.point + Vector3.up * placedItem.GetHeightOffset();
                placedItem.OnDropped(dropPos, transform.forward, 0f);
            }
            else
            {
                placedItem.transform.SetParent(holdPoint);
                placedItem.transform.localPosition = Vector3.zero;
                placedItem.transform.localRotation = Quaternion.identity;

                return;
            }
        }

        HeldItem = null;
        OnItemPlaced?.Invoke(placedItem);
    }

    public bool TryPassItem()
    {
        if (_currentTargetPlayer == null) return false;

        PlayerItemHandler targetHandler = _currentTargetPlayer.ItemHandler;
        if (targetHandler == null || targetHandler.HasItem) return false;

        ItemBase itemToPass = HeldItem;
        HeldItem = null;

        itemToPass.OnPickedUp(targetHandler.holdPoint);
        targetHandler.ReceiveItem(itemToPass);

        if (_currentTargetPlayer.PassOutline != null)
            _currentTargetPlayer.PassOutline.enabled = false;
        OnPassTargetLost?.Invoke(_currentTargetPlayer);

        _currentTargetPlayer = null;
        return true;
    }

    public void ReceiveItem(ItemBase item)
    {
        HeldItem = item;
        OnItemPickedUp?.Invoke(HeldItem);
    }

    #endregion

    #region Wrong Placement Return

    private void StartReturnItemToPlayer(ItemBase item, ItemPlacePoint point)
    {
        _pendingReturnItem = item;
        _pendingReturnPoint = point;
        _wrongPlacementTimer.Start(0.5f);
        _botController.GetBotManager().ShowWrongPlacementPanel(true);
    }

    private void UpdateReturnTimer()
    {
        _wrongPlacementTimer.Tick(Time.deltaTime);

        if (_wrongPlacementTimer.JustFinished)
        {
            _botController.GetBotManager().ShowWrongPlacementPanel(false);
            _pendingReturnPoint.Vacate();

            if (!HasItem && _pendingReturnItem != null)
            {
                _pendingReturnItem.OnPickedUp(holdPoint);
                HeldItem = _pendingReturnItem;
                OnItemPickedUp?.Invoke(HeldItem);
            }

            _pendingReturnItem = null;
            _pendingReturnPoint = null;
        }
    }

    #endregion

    #region Reset Logic

    public void ForceDropItem()
    {
        if (HeldItem != null)
        {
            HeldItem.transform.SetParent(null);
            HeldItem = null;
        }

        _pendingReturnItem = null;
        _currentTargetItem = null;
        _currentTargetPlacePoint = null;
        OnPlaceTargetChanged?.Invoke(false);
    }

    #endregion

    #region Helpers

    private void SetOutline(ItemBase item, bool state)
    {
        if (item != null)
        {
            item.SetHighlight(state);
        }
    }

    #endregion

    #region Gizmos

    private void OnDrawGizmos()
    {
        // Existing pass arc gizmo
        if (itemCheckPosition != null)
        {
            float angleStep = passArcAngle / (passRayCount - 1);
            float startAngle = -passArcAngle * 0.5f;

            Gizmos.color = _currentTargetPlayer != null ? Color.green : Color.yellow;

            for (int i = 0; i < passRayCount; i++)
            {
                float angle = startAngle + angleStep * i;
                Vector3 rayDir = Quaternion.Euler(0f, angle, 0f) * itemCheckPosition.forward;
                Gizmos.DrawRay(itemCheckPosition.position, rayDir * passRange);
            }
        }

        // Drop ray gizmo
        if (chestPosition == null) return;

        Vector3 rayOrigin = chestPosition.position
                          + transform.forward * dropForwardOffset
                          + Vector3.up * dropUpOffset;

        // Draw origin sphere
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(rayOrigin, 0.05f);

        // Check block hit
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit blockHit, dropRayLength, blockMask))
        {
            // Red ray to block hit point
            Gizmos.color = Color.red;
            Gizmos.DrawRay(rayOrigin, Vector3.down * blockHit.distance);
            Gizmos.DrawWireSphere(blockHit.point, 0.08f);

            // Faded red for remainder
            Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
            Gizmos.DrawRay(blockHit.point, Vector3.down * (dropRayLength - blockHit.distance));
        }
        else if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit groundHit, dropRayLength, groundMask))
        {
            // Green ray to ground hit
            Gizmos.color = Color.green;
            Gizmos.DrawRay(rayOrigin, Vector3.down * groundHit.distance);
            Gizmos.DrawWireSphere(groundHit.point, 0.08f);

            // Show where item will land
            if (HeldItem != null)
            {
                Vector3 dropPos = groundHit.point + Vector3.up * HeldItem.GetHeightOffset();
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(dropPos, Vector3.one * 0.15f);
            }

            // Faded green for remainder
            Gizmos.color = new Color(0f, 1f, 0f, 0.2f);
            Gizmos.DrawRay(groundHit.point, Vector3.down * (dropRayLength - groundHit.distance));
        }
        else
        {
            // Yellow — no hit at all
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(rayOrigin, Vector3.down * dropRayLength);
        }
    }

    #endregion
}