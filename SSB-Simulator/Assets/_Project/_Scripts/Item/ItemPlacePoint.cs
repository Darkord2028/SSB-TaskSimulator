using System;
using UnityEngine;

public class ItemPlacePoint : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private ItemType RequiredType;
    [SerializeField] private bool isCorrectPlacement = true;
    [SerializeField] private bool isEndGoal = false;

    [Header("Visual Feedback")]
    [SerializeField] private MeshRenderer _feedbackRenderer;
    [SerializeField] private Material _defaultMaterial;
    [SerializeField] private Material _highlightMaterial;
    [SerializeField] private Material _hintMaterial;

    public bool IsOccupied { get; private set; }
    public ItemType ItemType => RequiredType;
    public bool IsCorrectPlacement => isCorrectPlacement;
    public bool IsEndGoal => isEndGoal;

    public event Action OnStateChanged;

    private bool _isHintActive;

    private void Awake()
    {
        if (_feedbackRenderer != null)
        {
            _feedbackRenderer.material = _defaultMaterial;
            _feedbackRenderer.enabled = false;
        }
    }

    public void SetHighlight(bool isHighlighted)
    {
        if (_feedbackRenderer == null || IsOccupied || _isHintActive) return;

        _feedbackRenderer.enabled = isHighlighted;
        _feedbackRenderer.material = isHighlighted ? _highlightMaterial : _defaultMaterial;
    }

    public void SetHintHighlight(bool active)
    {
        if (_feedbackRenderer == null || IsOccupied || IsEndGoal) return;

        _isHintActive = active;
        _feedbackRenderer.enabled = active;
        _feedbackRenderer.material = active ? _hintMaterial : _defaultMaterial;
    }

    public void Occupy()
    {
        IsOccupied = true;
        _isHintActive = false;
        if (_feedbackRenderer != null) _feedbackRenderer.enabled = false;
        OnStateChanged?.Invoke();
    }

    public void Vacate()
    {
        IsOccupied = false;
        OnStateChanged?.Invoke();
    }
}