using System;
using UnityEngine;

public class PlacementHandles : MonoBehaviour
{
    [Header("Handle Config")]
    [SerializeField] private float handleLength = 1.2f;
    [SerializeField] private float handleThickness = 0.06f;
    [SerializeField] private float dragSensitivity = 0.01f;
    [SerializeField] private LayerMask handleLayerMask;

    public bool IsActive { get; private set; }
    public bool IsDragging { get; private set; }

    public event Action OnConfirmed;
    public event Action OnCancelled;

    private Camera _camera;
    private GameObject _handleRoot;
    private AxisHandle[] _handles = new AxisHandle[3];
    private AxisHandle _hoveredHandle;

    // Pointer (fed externally)
    private Vector2 _pointerPosition;

    // Drag
    private Vector3 _dragAxisWorld;
    private Vector3 _dragStartPointer;
    private Vector3 _dragStartPos;

    public void UpdatePointerPosition(Vector2 position)
    {
        _pointerPosition = position;
    }

    public void Activate()
    {
        _camera = Camera.main;
        SpawnHandles();
        IsActive = true;
    }

    public void Deactivate()
    {
        DestroyHandles();
        IsDragging = false;
        IsActive = false;
    }

    private void Update()
    {
        if (!IsActive) return;

        if (IsDragging)
            ProcessDrag();
        else
            ProcessHover();
    }

    private void SpawnHandles()
    {
        _handleRoot = new GameObject("_Handles");
        _handleRoot.transform.SetParent(transform);
        _handleRoot.transform.localPosition = Vector3.zero;
        _handleRoot.transform.localRotation = Quaternion.identity;

        Vector3 extents = Vector3.zero;
        var renderer = GetComponentInChildren<Renderer>();
        if (renderer != null)
        {
            extents = renderer.bounds.extents;
        }

        int handleLayer = GetHandleLayer();

        for (int i = 0; i < 3; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.layer = handleLayer;
            go.transform.SetParent(_handleRoot.transform);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var handle = go.AddComponent<AxisHandle>();
            handle.Init((PlacementAxis)i, handleLength, handleThickness, extents);
            _handles[i] = handle;
        }
    }

    private void DestroyHandles()
    {
        if (_handleRoot != null)
            Destroy(_handleRoot);

        _handles = new AxisHandle[3];
        _hoveredHandle = null;
    }

    private int GetHandleLayer()
    {
        for (int i = 0; i < 32; i++)
        {
            if ((handleLayerMask & (1 << i)) != 0)
                return i;
        }
        return 2;
    }

    private void ProcessHover()
    {
        // 1. Safety check: Ensure the pointer position contains valid numbers
        if (float.IsInfinity(_pointerPosition.x) || float.IsInfinity(_pointerPosition.y) ||
            float.IsNaN(_pointerPosition.x) || float.IsNaN(_pointerPosition.y))
        {
            return; // Exit early if the simulator sends garbage data
        }

        Ray ray = _camera.ScreenPointToRay(_pointerPosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, handleLayerMask))
        {
            var handle = hit.collider.GetComponent<AxisHandle>();
            if (handle != null && handle != _hoveredHandle)
            {
                if (_hoveredHandle != null)
                    _hoveredHandle.SetHighlighted(false);

                _hoveredHandle = handle;
                _hoveredHandle.SetHighlighted(true);
            }
        }
        else
        {
            if (_hoveredHandle != null)
            {
                _hoveredHandle.SetHighlighted(false);
                _hoveredHandle = null;
            }
        }
    }

    private void ProcessDrag()
    {
        if (float.IsInfinity(_pointerPosition.x) || float.IsInfinity(_pointerPosition.y) ||
            float.IsNaN(_pointerPosition.x) || float.IsNaN(_pointerPosition.y))
        {
            return;
        }

        Vector3 pointerDelta = (Vector3)_pointerPosition - _dragStartPointer;

        Vector3 screenStart = _camera.WorldToScreenPoint(_dragStartPos);
        Vector3 screenEnd = _camera.WorldToScreenPoint(_dragStartPos + _dragAxisWorld);
        Vector3 screenDir = (screenEnd - screenStart).normalized;

        float dragAmount = Vector3.Dot(pointerDelta, screenDir) * dragSensitivity;
        transform.position = _dragStartPos + _dragAxisWorld * dragAmount;
    }

    public void PointerDown()
    {
        if (!IsActive || _hoveredHandle == null) return;

        IsDragging = true;
        _dragAxisWorld = _handleRoot.transform.TransformDirection(_hoveredHandle.GetLocalAxisDirection());
        _dragStartPointer = _pointerPosition;
        _dragStartPos = transform.position;
    }

    public void PointerUp()
    {
        IsDragging = false;
    }

    public void Rotate(float direction, float step = 15f)
    {
        if (!IsActive || IsDragging) return;
        transform.Rotate(Vector3.up, direction * step, Space.World);
    }

    public void Confirm()
    {
        if (!IsActive) return;
        Deactivate();
        OnConfirmed?.Invoke();
    }

    public void CancelPlacement()
    {
        if (!IsActive) return;
        Deactivate();
        OnCancelled?.Invoke();
    }
}