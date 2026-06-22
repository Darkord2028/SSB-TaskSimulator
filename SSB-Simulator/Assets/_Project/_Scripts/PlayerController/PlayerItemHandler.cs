using System;
using UnityEngine;

public class PlayerItemHandler : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private float pickupRadius = 2f;
    [SerializeField] private float dropForce = 5f;

    [Header("References")]
    [SerializeField] private Transform holdPoint;

    public ItemBase HeldItem { get; private set; }
    public bool HasItem => HeldItem != null;
    public bool IsPlacementActive => _placement != null && _placement.IsActive;

    public event Action<ItemBase> OnItemPickedUp;
    public event Action<ItemBase> OnItemPlaced;
    public event Action<ItemBase> OnItemDropped;

    private ItemPlacementController _placement;

    private void Awake()
    {
        _placement = GetComponent<ItemPlacementController>();
        _placement.OnPlacementConfirmed += HandlePlacementConfirmed;
        _placement.OnPlacementCancelled += HandlePlacementCancelled;
    }

    // Called by interact input
    public void TryInteract()
    {
        if (_placement.IsActive)
        {
            _placement.TryConfirm();
            return;
        }

        if (HasItem)
        {
            _placement.BeginPlacement(HeldItem, HeldItem.transform, holdPoint);
            return;
        }

        TryPickup();
    }

    // Called by cancel input
    public void TryCancelPlacement()
    {
        if (_placement.IsActive)
            _placement.Cancel();
    }

    // Called by rotate input (pass -1 or +1)
    public void RotatePlacement(float direction)
    {
        _placement.Rotate(direction);
    }

    public void ForceDropItem()
    {
        if (!HasItem) return;

        if (_placement.IsActive)
            _placement.Cancel();

        Vector3 dropPos = holdPoint.position + transform.forward * 0.5f;
        ItemBase dropped = HeldItem;
        HeldItem.OnDropped(dropPos, transform.forward, dropForce);
        HeldItem = null;
        OnItemDropped?.Invoke(dropped);
    }

    public void MovePlacement(Vector2 input)
    {
        _placement.HandleMoveInput(input);
    }

    private void TryPickup()
    {
        ItemBase item = ItemRegistry.GetNearest(transform.position, pickupRadius);
        if (item == null || !item.CanPickUp) return;

        HeldItem = item;
        HeldItem.OnPickedUp(holdPoint);
        OnItemPickedUp?.Invoke(HeldItem);
    }

    private void HandlePlacementConfirmed(IPickable item)
    {
        ItemBase placed = HeldItem;
        HeldItem = null;
        OnItemPlaced?.Invoke(placed);
    }

    private void HandlePlacementCancelled()
    {
        // Item returned to holdPoint, HeldItem reference stays valid
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, pickupRadius);
    }
}