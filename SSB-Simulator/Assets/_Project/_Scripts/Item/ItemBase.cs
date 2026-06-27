using UnityEngine;

public enum ItemType { None, Plank, Balli, Rope, Load }

public class ItemBase : MonoBehaviour, IPickable
{
    [Header("Item Config")]
    [SerializeField] private string itemName;
    [SerializeField] private ItemType itemType;

    public virtual string ItemName => itemName;
    public virtual ItemType Type => itemType;

    public bool IsHeld { get; private set; }
    public ItemPlacePoint AssignedPoint { get; private set; }
    public virtual bool CanPickUp => !IsHeld;


    private Collider[] _colliders;
    private Outline _outline;

    protected virtual void Awake()
    {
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

        foreach (var col in _colliders) col.enabled = false;

        transform.SetParent(holdPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public virtual void OnDropped(Vector3 dropPosition, Vector3 dropDirection, float force)
    {
        IsHeld = false;
        transform.SetParent(null);
        transform.position = dropPosition;

        foreach (var col in _colliders) col.enabled = true;

    }

    public virtual void OnPlaced(Vector3 position, Quaternion rotation)
    {
        IsHeld = false;
        transform.SetParent(null);
        transform.position = position;
        transform.rotation = rotation;

        foreach (var col in _colliders) col.enabled = true;

    }

    public virtual void OnPlaced(ItemPlacePoint placePoint)
    {
        IsHeld = false;
        AssignedPoint = placePoint;
        transform.SetParent(null);

        foreach (var col in _colliders) col.enabled = true;

    }

    public Outline GetOutline => _outline;
}