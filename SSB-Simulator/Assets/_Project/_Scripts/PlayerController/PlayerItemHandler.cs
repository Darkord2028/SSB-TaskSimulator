using System;
using System.Collections;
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

    [Header("References")]
    [SerializeField] private Transform holdPoint;

    [Header("Events")]
    [SerializeField] private UnityEvent OnCorrectPlacement;
    [SerializeField] private UnityEvent OnWrongPlacement;

    public ItemBase HeldItem { get; private set; }
    public bool HasItem => HeldItem != null;

    public event Action<ItemBase> OnItemPickedUp;
    public event Action<ItemBase> OnItemPlaced;

    private BotController _botController;

    private ItemBase _currentTargetItem;
    private ItemPlacePoint _currentTargetPlacePoint;
    private Collider[] _hitColliders;

    private void Awake()
    {
        _hitColliders = new Collider[maxHitsToDetect];
    }

    private void Start()
    {
        _botController = GetComponent<BotController>();
    }

    private void Update()
    {
        if (!HasItem)
        {
            UpdatePickupTarget();
            if (_currentTargetPlacePoint != null)
            {
                _currentTargetPlacePoint.SetHighlight(false);
                _currentTargetPlacePoint = null;
            }
        }
        else
        {
            UpdatePlacePointTarget();
            if (_currentTargetItem != null)
            {
                SetOutline(_currentTargetItem, false);
                _currentTargetItem = null;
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

    private void SetOutline(ItemBase item, bool state)
    {
        Outline outline = item.GetOutline;
        if (outline != null) outline.enabled = state;
    }

    public void TryInteract()
    {
        if (HasItem) PlaceItem();
        else TryPickup();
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
                StartCoroutine(ReturnItemToPlayer(placedItem, pointToAssign));
                HeldItem = null;
                return;
            }
        }
        else
        {
            Vector3 spawnPos = transform.position;
            if (Physics.Raycast(spawnPos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 10f, groundMask))
            {
                spawnPos.y = hit.point.y;
            }
            placedItem.transform.position = spawnPos;
        }

        placedItem.OnPlaced(pointToAssign);
        HeldItem = null;
        OnItemPlaced?.Invoke(placedItem);
    }

    private IEnumerator ReturnItemToPlayer(ItemBase item, ItemPlacePoint point)
    {
        _botController.GetBotManager().ShowWrongPlacementPanel(true);
        yield return new WaitForSeconds(0.5f);
        _botController.GetBotManager().ShowWrongPlacementPanel(false);
        point.Vacate();
        item.OnPickedUp(holdPoint);
        HeldItem = item;
        OnItemPickedUp?.Invoke(HeldItem);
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
}