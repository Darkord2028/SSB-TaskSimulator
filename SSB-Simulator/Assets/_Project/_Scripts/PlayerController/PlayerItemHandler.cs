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

    [Header("Item Passing")]
    [SerializeField] private LayerMask playerMask;
    [SerializeField] private Transform itemCheckPosition;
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
            UpdatePickupTarget();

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
            UpdatePlacePointTarget();
            UpdatePassTarget();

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
                SetOutline(_currentTargetItem, false);

            _currentTargetItem = bestItem;

            if (_currentTargetItem != null)
                SetOutline(_currentTargetItem, true);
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
                if (placePoint == null || placePoint.IsOccupied || placePoint.ItemType != HeldItem.Type)
                    continue;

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
                _currentTargetPlacePoint.SetHighlight(true);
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
            Vector3 spawnPos = transform.position;
            if (Physics.Raycast(spawnPos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 10f, groundMask))
                spawnPos.y = hit.point.y;

            placedItem.OnDropped(spawnPos, transform.forward, 0f);
            HeldItem = null;
            OnItemPlaced?.Invoke(placedItem);
            return;
        }

        placedItem.OnPlaced(pointToAssign);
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

    #region Helpers

    private void SetOutline(ItemBase item, bool state)
    {
        Outline outline = item.GetOutline;
        if (outline != null) outline.enabled = state;
    }

    #endregion

    #region Gizmos

    private void OnDrawGizmos()
    {
        if (itemCheckPosition == null) return;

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

    #endregion
}