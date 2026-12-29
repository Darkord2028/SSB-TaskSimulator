using SSB;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum ItemType { None, Plank, Balli, Rope, Load, SmallBalli }

public class ItemBase : MonoBehaviour, IPickable
{
    public static event Action<ItemBase> OnAnyItemOverloadGameOver;

    [Header("Item Config")]
    [SerializeField] private ItemType itemType;

    [Header("Rule Constraints")]
    [SerializeField] private int maxBotsAllowed = 1;
    [SerializeField] private float overloadPanelShowTime = 1f;
    [Tooltip("Seconds of continuous overload before triggering Game Over.")]
    [SerializeField] private float overloadGameOverDelay = 3f;

    [Header("Drop")]
    [SerializeField] private Transform dropAnchor;

    [Header("Detection Volume")]
    [SerializeField] private LayerMask botLayerMask;
    [SerializeField] private Vector3 detectionExtents = new Vector3(0.5f, 0.2f, 2f);
    [SerializeField] private Vector3 detectionOffset = new Vector3(0f, 0.1f, 0f);

    [Header("Events")]
    [SerializeField] private UnityEvent OnOverload;
    [SerializeField] private UnityEvent OnOverloadGameOver;

    public virtual ItemType Type => itemType;
    public bool IsHeld { get; private set; }
    public ItemPlacePoint AssignedPoint { get; private set; }
    public bool IsOverloaded => _isCurrentlyOverloaded;
    public float OverloadProgress => overloadGameOverDelay > 0f
        ? Mathf.Clamp01(_overloadElapsed / overloadGameOverDelay)
        : 0f;

    public virtual bool CanPickUp
    {
        get
        {
            if (IsHeld) return false;

            if (_botsOnItem.Count > 0) return false;

            if (AssignedPoint != null && AssignedPoint.IsLockedByDependent())
                return false;

            return true;
        }
    }

    private BotManager BotManager => GameContext.Instance != null ? GameContext.Instance.BotManager : null;

    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private Outline[] _outlines;
    private Collider[] _colliders;
    private Rigidbody _rb;
    private Collider[] _hitBots = new Collider[10];
    private HashSet<BotController> _botsOnItem = new HashSet<BotController>();
    private bool _isCurrentlyOverloaded;
    private bool _hasTriggeredGameOver;
    private float _overloadElapsed;
    private CountdownTimer _overloadPanelTimer;

    #region Unity Callbacks

    protected virtual void Awake()
    {
        _colliders = GetComponentsInChildren<Collider>();
        _rb = GetComponent<Rigidbody>();
        _outlines = GetComponentsInChildren<Outline>(true);

        _startPosition = transform.position;
        _startRotation = transform.rotation;
    }

    private void Update()
    {
        if (!IsHeld)
            DetectBotsStandingOnItem();

        _overloadPanelTimer.Tick(Time.deltaTime);
        if (_overloadPanelTimer.JustFinished && !_isCurrentlyOverloaded)
            BotManager?.ShowItemOverloadPanel(false);
    }

    #endregion

    #region Detection & Rules

    private void DetectBotsStandingOnItem()
    {
        Vector3 boxCenter = transform.position + transform.TransformDirection(detectionOffset);
        int hitCount = Physics.OverlapBoxNonAlloc(boxCenter, detectionExtents, _hitBots, transform.rotation, botLayerMask);

        _botsOnItem.Clear();

        for (int i = 0; i < hitCount; i++)
        {
            BotController bot = _hitBots[i].GetComponentInParent<BotController>();
            if (bot != null)
                _botsOnItem.Add(bot);
        }

        CheckWeightLimit();
    }

    private void CheckWeightLimit()
    {
        if (_hasTriggeredGameOver) return;

        if (_botsOnItem.Count > maxBotsAllowed)
        {
            if (!_isCurrentlyOverloaded)
            {
                _isCurrentlyOverloaded = true;
                _overloadElapsed = 0f;
                BotManager?.ShowItemOverloadPanel(true);
                OnOverload?.Invoke();
            }

            _overloadElapsed += Time.deltaTime;

            if (_overloadElapsed >= overloadGameOverDelay)
            {
                TriggerOverloadGameOver();
            }
        }
        else if (_isCurrentlyOverloaded)
        {
            _isCurrentlyOverloaded = false;
            _overloadElapsed = 0f;

            // Keep the warning visible briefly after clearing, or hide immediately if <= 0
            if (overloadPanelShowTime > 0f)
                _overloadPanelTimer.Start(overloadPanelShowTime);
            else
                BotManager?.ShowItemOverloadPanel(false);
        }
    }

    private void TriggerOverloadGameOver()
    {
        _hasTriggeredGameOver = true;
        BotManager?.ShowItemOverloadPanel(false);

        Debug.Log($"[ItemBase] '{name}' overloaded for {overloadGameOverDelay}s -> Triggering Game Over.");

        OnOverloadGameOver?.Invoke();
        OnAnyItemOverloadGameOver?.Invoke(this);
    }

    public virtual void ResetToStart()
    {
        transform.SetParent(null);
        transform.position = _startPosition;
        transform.rotation = _startRotation;

        if (_isCurrentlyOverloaded)
            BotManager?.ShowItemOverloadPanel(false);

        IsHeld = false;
        AssignedPoint = null;
        _botsOnItem.Clear();
        _isCurrentlyOverloaded = false;
        _hasTriggeredGameOver = false;
        _overloadElapsed = 0f;

        foreach (var col in _colliders)
            col.enabled = true;

        if (_rb != null) _rb.isKinematic = false;

        SetHighlight(false);
        OnReset();
    }

    protected virtual void OnReset() { }

    #endregion

    #region IPickable

    public virtual void OnPickedUp(Transform holdPoint)
    {
        if (_isCurrentlyOverloaded)
            BotManager?.ShowItemOverloadPanel(false);

        IsHeld = true;
        _botsOnItem.Clear();
        _isCurrentlyOverloaded = false;
        _overloadElapsed = 0f;

        if (AssignedPoint != null)
        {
            AssignedPoint.Vacate();
            AssignedPoint = null;
        }

        if (_rb != null) _rb.isKinematic = true;

        foreach (var col in _colliders)
            col.enabled = false;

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
            col.enabled = true;

        if (_rb != null) _rb.isKinematic = true;
    }

    public virtual void OnPlaced(Vector3 position, Quaternion rotation)
    {
        IsHeld = false;
        transform.SetParent(null);
        transform.position = position;
        transform.rotation = rotation;

        foreach (var col in _colliders)
            col.enabled = true;

        if (_rb != null) _rb.isKinematic = true;
    }

    public virtual void OnPlaced(ItemPlacePoint placePoint)
    {
        IsHeld = false;
        AssignedPoint = placePoint;
        transform.SetParent(null);

        foreach (var col in _colliders)
            col.enabled = true;

        if (_rb != null) _rb.isKinematic = true;
    }

    public float GetHeightOffset()
    {
        if (dropAnchor != null)
            return transform.position.y - dropAnchor.position.y;

        return 0f;
    }

    public virtual void SetHighlight(bool state)
    {
        if (_outlines == null) return;

        foreach (Outline outline in _outlines)
        {
            if (outline != null)
                outline.enabled = state;
        }
    }

    #endregion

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