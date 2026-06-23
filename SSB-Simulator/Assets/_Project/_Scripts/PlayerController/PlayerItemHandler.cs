using System;
using UnityEngine;

public class PlayerItemHandler : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private float pickupRadius = 2f;
    [SerializeField] private LayerMask groundMask;

    [Header("References")]
    [SerializeField] private Transform holdPoint;

    public ItemBase HeldItem { get; private set; }
    public bool HasItem => HeldItem != null;
    public bool IsPlacing => HeldItem != null && HeldItem.Handles != null && HeldItem.Handles.IsActive;

    public event Action<ItemBase> OnItemPickedUp;
    public event Action<ItemBase> OnItemPlaced;

    public void TryInteract()
    {
        // Confirm placement
        if (IsPlacing)
        {
            HeldItem.Handles.Confirm();
            return;
        }

        // Start placement mode
        if (HasItem)
        {
            StartPlacement();
            return;
        }

        // Pick up
        TryPickup();
    }

    public void TryCancelPlacement()
    {
        if (IsPlacing)
            HeldItem.Handles.CancelPlacement();
    }

    public void RotatePlacement(float direction)
    {
        if (IsPlacing)
            HeldItem.Handles.Rotate(direction);
    }

    public void PointerDown()
    {
        if (IsPlacing)
            HeldItem.Handles.PointerDown();
    }

    public void PointerUp()
    {
        if (IsPlacing)
            HeldItem.Handles.PointerUp();
    }

    public void UpdatePointerPosition(Vector2 position)
    {
        if (IsPlacing)
            HeldItem.Handles.UpdatePointerPosition(position);
    }

    private void StartPlacement()
    {
        // Unparent and place on ground in front of player
        HeldItem.transform.SetParent(null);

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();
        Vector3 spawnPos = transform.position + forward * 2f;

        if (Physics.Raycast(spawnPos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 10f, groundMask))
            spawnPos.y = hit.point.y;

        HeldItem.transform.position = spawnPos;

        // Activate handles on the item
        HeldItem.Handles.Activate();
        HeldItem.Handles.OnConfirmed += HandleConfirmed;
        HeldItem.Handles.OnCancelled += HandleCancelled;
    }

    private void TryPickup()
    {
        ItemBase item = ItemRegistry.GetNearest(transform.position, pickupRadius);
        if (item == null || !item.CanPickUp) return;

        HeldItem = item;
        HeldItem.OnPickedUp(holdPoint);
        OnItemPickedUp?.Invoke(HeldItem);
    }

    private void HandleConfirmed()
    {
        HeldItem.Handles.OnConfirmed -= HandleConfirmed;
        HeldItem.Handles.OnCancelled -= HandleCancelled;

        ItemBase placed = HeldItem;
        placed.OnPlaced(placed.transform.position, placed.transform.rotation);
        HeldItem = null;
        OnItemPlaced?.Invoke(placed);
    }

    private void HandleCancelled()
    {
        HeldItem.Handles.OnConfirmed -= HandleConfirmed;
        HeldItem.Handles.OnCancelled -= HandleCancelled;

        // Return to hand
        HeldItem.OnPickedUp(holdPoint);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, pickupRadius);
    }
}