using System;
using UnityEngine;

public class ItemPlacePoint : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] ItemType RequiredType;
    [SerializeField] private bool isCorrectPlacement = true;

    [Header("Visual Feedback")]
    [SerializeField] private MeshRenderer _feedbackRenderer;
    [SerializeField] private Material _defaultMaterial;
    [SerializeField] private Material _highlightMaterial;

    public bool IsOccupied { get; private set; }

    public ItemType ItemType => RequiredType;
    public bool IsCorrectPlacement => isCorrectPlacement;

    public event Action OnStateChanged;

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
        if (_feedbackRenderer == null || IsOccupied) return;

        _feedbackRenderer.enabled = isHighlighted;
        _feedbackRenderer.material = isHighlighted ? _highlightMaterial : _defaultMaterial;
    }

    public void Occupy()
    {
        IsOccupied = true;
        if (_feedbackRenderer != null) _feedbackRenderer.enabled = false;

        OnStateChanged?.Invoke();
    }

    public void Vacate()
    {
        IsOccupied = false;

        OnStateChanged?.Invoke();
    }
}