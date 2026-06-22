using System;
using UnityEngine;

public class ItemPlacementController : MonoBehaviour
{
    [Header("Placement Config")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform cameraReference;
    [SerializeField] private float placementMoveSpeed = 8f;
    [SerializeField] private float rotationStep = 15f;
    [SerializeField] private float groundRayHeight = 5f;
    [SerializeField] private float positionSmoothSpeed = 15f;
    [SerializeField] private float initialDistance = 2f;
    [SerializeField] private LayerMask placementSurfaceMask;
    [SerializeField] private bool alignToSurfaceNormal = false;

    public bool IsActive { get; private set; }
    public bool IsValidPlacement { get; private set; }

    public event Action<IPickable> OnPlacementConfirmed;
    public event Action OnPlacementCancelled;

    private IPickable _item;
    private Transform _itemTransform;
    private float _currentRotationY;
    private Transform _holdPoint;

    // XZ position the item is being placed at
    private Vector3 _placementPositionXZ;

    private void Start()
    {
        if (playerTransform == null) playerTransform = this.transform;
        if (cameraReference == null) cameraReference = Camera.main.transform;
    }

    private void Update()
    {
        if (!IsActive || _item == null) return;
        UpdatePreview();
    }

    public void BeginPlacement(IPickable item, Transform itemTransform, Transform holdPoint)
    {
        _item = item;
        _itemTransform = itemTransform;
        _holdPoint = holdPoint;
        _currentRotationY = playerTransform.eulerAngles.y;

        // Start the placement point in front of the player
        Vector3 forward = playerTransform.forward;
        forward.y = 0f;
        _placementPositionXZ = playerTransform.position + forward.normalized * initialDistance;

        _itemTransform.SetParent(null);
        IsActive = true;
    }

    // Called every frame with raw move input when placement is active
    public void HandleMoveInput(Vector2 input)
    {
        if (!IsActive) return;

        Vector3 camForward = cameraReference.forward;
        Vector3 camRight = cameraReference.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDir = camForward * input.y + camRight * input.x;
        _placementPositionXZ += moveDir * placementMoveSpeed * Time.deltaTime;
    }

    private void UpdatePreview()
    {
        // Raycast straight down from above the placement XZ point
        Vector3 rayOrigin = _placementPositionXZ + Vector3.up * groundRayHeight;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, groundRayHeight * 2f, placementSurfaceMask))
        {
            IsValidPlacement = true;

            _itemTransform.position = Vector3.Lerp(
                _itemTransform.position, hit.point, positionSmoothSpeed * Time.deltaTime);

            Quaternion yRotation = Quaternion.Euler(0f, _currentRotationY, 0f);
            _itemTransform.rotation = alignToSurfaceNormal
                ? Quaternion.FromToRotation(Vector3.up, hit.normal) * yRotation
                : yRotation;
        }
        else
        {
            IsValidPlacement = false;
            _itemTransform.position = Vector3.Lerp(
                _itemTransform.position, _placementPositionXZ, positionSmoothSpeed * Time.deltaTime);
        }
    }

    public void Rotate(float direction)
    {
        if (!IsActive) return;
        _currentRotationY += direction * rotationStep;
    }

    public bool TryConfirm()
    {
        if (!IsActive || !IsValidPlacement) return false;

        IPickable placed = _item;
        placed.OnPlaced(_itemTransform.position, _itemTransform.rotation);

        _item = null;
        _itemTransform = null;
        IsActive = false;

        OnPlacementConfirmed?.Invoke(placed);
        return true;
    }

    public void Cancel()
    {
        if (!IsActive) return;

        _itemTransform.SetParent(_holdPoint);
        _itemTransform.localPosition = Vector3.zero;
        _itemTransform.localRotation = Quaternion.identity;

        _item = null;
        _itemTransform = null;
        IsActive = false;

        OnPlacementCancelled?.Invoke();
    }
}