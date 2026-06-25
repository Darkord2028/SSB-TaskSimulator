using UnityEngine;

public enum ItemType
{
    None,
    Plank,
    Balli,
    Rope
}
public abstract class ItemBase : MonoBehaviour, IPickable
{
    public abstract string ItemName { get; }
    public abstract ItemType Type { get; }
    public abstract Sprite ItemSprite { get; }

    public bool IsHeld { get; private set; }

    public ItemPlacePoint AssignedPoint { get; private set; }

    public virtual bool CanPickUp => !IsHeld;

    [Header("Physics")]
    [SerializeField] private bool keepPhysicsOnPlaced = true;

    private Rigidbody _rb;
    private Collider[] _colliders;
    private Outline _outline;

    protected virtual void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _colliders = GetComponents<Collider>();
        _outline = GetComponent<Outline>();
    }


    private void OnEnable() => ItemRegistry.Register(this);
    private void OnDisable() => ItemRegistry.Unregister(this);

    public virtual void OnPickedUp(Transform holdPoint)
    {
        IsHeld = true;

        if (AssignedPoint != null)
        {
            AssignedPoint.Vacate();
            AssignedPoint = null;
        }

        if (_rb != null)
            _rb.isKinematic = true;

        foreach (var col in _colliders)
            col.enabled = false;

        transform.SetParent(holdPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public virtual void OnDropped(Vector3 dropPosition, Vector3 dropDirection, float force)
    {
        Debug.LogWarning("OnDropped Called!");
        IsHeld = false;

        transform.SetParent(null);
        transform.position = dropPosition;

        foreach (var col in _colliders)
            col.enabled = true;

        if (_rb != null)
        {
            _rb.isKinematic = !keepPhysicsOnPlaced;
        }
    }

    public virtual void OnPlaced(Vector3 position, Quaternion rotation)
    {
        IsHeld = false;

        transform.SetParent(null);
        transform.position = position;
        transform.rotation = rotation;

        foreach (var col in _colliders)
            col.enabled = true;

        if (_rb != null)
        {
            _rb.isKinematic = !keepPhysicsOnPlaced;
        }
    }

    public virtual void OnPlaced(ItemPlacePoint placePoint)
    {
        IsHeld = false;

        AssignedPoint = placePoint;

        transform.SetParent(null);

        foreach (var col in _colliders)
            col.enabled = true;

        if (_rb != null)
        {
            _rb.isKinematic = !keepPhysicsOnPlaced;
        }
    }

    public Outline GetOutline => _outline;
}