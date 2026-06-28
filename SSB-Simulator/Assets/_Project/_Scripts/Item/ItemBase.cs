using SSB;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum ItemType { None, Plank, Balli, Rope, Load }

public class ItemBase : MonoBehaviour, IPickable
{
    [Header("Item Config")]
    [SerializeField] private string itemName;
    [SerializeField] private ItemType itemType;

    [Header("Rule Constraints")]
    [Tooltip("How many bots can stand on this before triggering a penalty?")]
    [SerializeField] private int maxBotsAllowed = 1;
    [SerializeField] private float overloadPanelShowTime = 1f;

    [Header("Detection Volume")]
    [Tooltip("The layer your Bots are on.")]
    [SerializeField] private LayerMask botLayerMask;
    [Tooltip("Half-size of the detection box. Scale this to match your item's length/width.")]
    [SerializeField] private Vector3 detectionExtents = new Vector3(0.5f, 0.2f, 2f);
    [Tooltip("Offset from the center of the item.")]
    [SerializeField] private Vector3 detectionOffset = new Vector3(0f, 0.1f, 0f);

    [Header("Events")]
    [SerializeField] private UnityEvent OnOverload;

    public virtual string ItemName => itemName;
    public virtual ItemType Type => itemType;

    public bool IsHeld { get; private set; }
    public ItemPlacePoint AssignedPoint { get; private set; }
    public virtual bool CanPickUp => !IsHeld;

    private Collider[] _colliders;
    private Outline _outline;
    private BotManager _botManager;

    private Collider[] _hitBots = new Collider[10];
    private HashSet<BotController> _botsOnItem = new HashSet<BotController>();
    private bool _isCurrentlyOverloaded = false;

    protected virtual void Awake()
    {
        _botManager = FindFirstObjectByType<BotManager>();
        _colliders = GetComponentsInChildren<Collider>();
        _outline = GetComponent<Outline>();
    }

    private void Update()
    {
        if (!IsHeld && AssignedPoint != null)
        {
            DetectBotsStandingOnItem();
        }
    }

    private void DetectBotsStandingOnItem()
    {
        Vector3 boxCenter = transform.position + transform.TransformDirection(detectionOffset);

        int hitCount = Physics.OverlapBoxNonAlloc(boxCenter, detectionExtents, _hitBots, transform.rotation, botLayerMask);

        _botsOnItem.Clear();

        for (int i = 0; i < hitCount; i++)
        {
            BotController bot = _hitBots[i].GetComponentInParent<BotController>();
            if (bot != null)
            {
                _botsOnItem.Add(bot);
            }
        }

        CheckWeightLimit();
    }

    private void CheckWeightLimit()
    {
        if (_botsOnItem.Count > maxBotsAllowed)
        {
            if (!_isCurrentlyOverloaded)
            {
                _isCurrentlyOverloaded = true;
                Debug.LogWarning($"[RULE VIOLATION] {ItemName} overloaded! {_botsOnItem.Count} bots on it.");
                StartCoroutine(ShowItemOverloadPanel());
                OnOverload?.Invoke();
            }
        }
        else
        {
            _isCurrentlyOverloaded = false;
        }
    }

    private IEnumerator ShowItemOverloadPanel()
    {
        if (_botManager != null)
        {
            _botManager.ShowItemOverloadPanel(true);
            yield return new WaitForSeconds(overloadPanelShowTime);
            _botManager.ShowItemOverloadPanel(false);
        }
    }

    public virtual void OnPickedUp(Transform holdPoint)
    {
        IsHeld = true;
        _botsOnItem.Clear();
        _isCurrentlyOverloaded = false;

        if (AssignedPoint != null)
        {
            AssignedPoint.Vacate();
            AssignedPoint = null;
        }

        foreach (var col in _colliders)
        {
            col.enabled = false;
        }

        transform.SetParent(holdPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public virtual void OnDropped(Vector3 dropPosition, Vector3 dropDirection, float force)
    {
        IsHeld = false;
        transform.SetParent(null);
        transform.position = dropPosition;

        foreach (var col in _colliders)
        {
            col.enabled = true;
        }
    }

    public virtual void OnPlaced(Vector3 position, Quaternion rotation)
    {
        IsHeld = false;
        transform.SetParent(null);
        transform.position = position;
        transform.rotation = rotation;

        foreach (var col in _colliders)
        {
            col.enabled = true;
        }
    }

    public virtual void OnPlaced(ItemPlacePoint placePoint)
    {
        IsHeld = false;
        AssignedPoint = placePoint;
        transform.SetParent(null);

        foreach (var col in _colliders)
        {
            col.enabled = true;
        }
    }

    public Outline GetOutline => _outline;

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.4f);

        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);

        Gizmos.DrawCube(detectionOffset, detectionExtents * 2f);

        Gizmos.matrix = oldMatrix;
    }

    #endregion
}