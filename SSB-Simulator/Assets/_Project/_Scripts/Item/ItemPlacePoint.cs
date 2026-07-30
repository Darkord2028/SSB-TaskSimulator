using SSB;
using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemPlacePoint : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private ItemType RequiredType;
    [SerializeField] private bool isCorrectPlacement = true;
    [SerializeField] private bool isEndGoal = false;

    [Header("Prerequisites")]
    [SerializeField] private List<ItemPlacePoint> requiredFilledPoints;

    [Header("Visual Feedback")]
    [SerializeField] private MeshRenderer _feedbackRenderer;
    [SerializeField] private Material _defaultMaterial;
    [SerializeField] private Material _highlightMaterial;
    [SerializeField] private Material _hintMaterial;
    [SerializeField] private Material _endMaterial;

    [Header("Ropes")]
    [SerializeField] private RopeType _ropeType;

    public bool IsOccupied { get; private set; }
    public ItemType ItemType => RequiredType;
    public RopeType RopeType => _ropeType;
    public List<ItemPlacePoint> RequiredFilledPoints => requiredFilledPoints;

    public bool IsCorrectPlacement => isCorrectPlacement && PrerequisitesMet;

    public bool IsEndGoal => isEndGoal;
    public bool IsSolved => isSolved;

    public bool PrerequisitesMet
    {
        get
        {
            if (requiredFilledPoints == null || requiredFilledPoints.Count == 0) return true;
            foreach (ItemPlacePoint point in requiredFilledPoints)
            {
                if (point == null || point == this) continue;

                if (!point.IsOccupied) return false;
            }
            return true;
        }
    }

    private List<ItemPlacePoint> _dependentPoints = new List<ItemPlacePoint>();

    public event Action OnStateChanged;

    private Outline _outline;
    private LevelResultReporter _levelReporter;

    private bool isSolved;
    private bool _isHintActive;

    private void Awake()
    {
        _outline = GetComponentInChildren<Outline>();
    }

    private void Start()
    {
        if (_feedbackRenderer != null)
        {
            _feedbackRenderer.material = isEndGoal ? _endMaterial : _defaultMaterial;
            _feedbackRenderer.enabled = isEndGoal;
        }

        if (requiredFilledPoints != null)
        {
            foreach (var preReq in requiredFilledPoints)
            {
                if (preReq != null)
                    preReq.RegisterDependent(this);
            }
        }
    }

    private void OnEnable()
    {
        if (requiredFilledPoints == null) return;
        foreach (ItemPlacePoint point in requiredFilledPoints)
            if (point != null) point.OnStateChanged += RefreshHighlight;
    }

    private void OnDisable()
    {
        if (requiredFilledPoints == null) return;
        foreach (ItemPlacePoint point in requiredFilledPoints)
            if (point != null) point.OnStateChanged -= RefreshHighlight;
    }

    public void SetHighlight(bool isHighlighted)
    {
        if (_feedbackRenderer == null || IsOccupied || _isHintActive) return;

        if (!isEndGoal && _levelReporter != null && _levelReporter.GetLevel() > 5) return;

        if (isHighlighted)
        {
            _feedbackRenderer.enabled = true;
            _feedbackRenderer.material = _highlightMaterial;
        }
        else
        {
            _feedbackRenderer.enabled = isEndGoal;
            _feedbackRenderer.material = isEndGoal ? _endMaterial : _defaultMaterial;
        }
    }

    public void SetHintHighlight(bool active)
    {
        if (_feedbackRenderer == null || IsOccupied || IsEndGoal) return;
        _isHintActive = active;
        _feedbackRenderer.enabled = active;
        _feedbackRenderer.material = active ? _hintMaterial : _defaultMaterial;
        if (_outline != null) _outline.enabled = active;
    }

    public void Occupy()
    {
        IsOccupied = true;
        _isHintActive = false;

        if (_feedbackRenderer != null) _feedbackRenderer.enabled = false;

        if (RequiredType == ItemType.Plank) isSolved = true;

        OnStateChanged?.Invoke();
    }

    public void Vacate()
    {
        IsOccupied = false;

        if (_feedbackRenderer != null && isEndGoal)
        {
            _feedbackRenderer.enabled = true;
            _feedbackRenderer.material = _endMaterial;
        }

        OnStateChanged?.Invoke();
    }

    public void RegisterDependent(ItemPlacePoint dependent)
    {
        if (!_dependentPoints.Contains(dependent))
            _dependentPoints.Add(dependent);
    }

    public bool IsLockedByDependent()
    {
        foreach (var dep in _dependentPoints)
        {
            if (dep != null && dep.IsOccupied)
                return true;
        }
        return false;
    }

    public void SetLevelReporter(LevelResultReporter levelReporter)
    {
        _levelReporter = levelReporter;
    }

    private void RefreshHighlight()
    {
        if (_feedbackRenderer == null || IsOccupied) return;

        if (_feedbackRenderer.enabled)
        {
            _feedbackRenderer.material = isEndGoal ? _endMaterial : _defaultMaterial;
        }
    }
}