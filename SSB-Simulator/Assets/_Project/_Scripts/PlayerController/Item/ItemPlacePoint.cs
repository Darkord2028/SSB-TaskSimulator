using UnityEngine;

public class ItemPlacePoint : MonoBehaviour
{
    [Header("Configuration")]
    public ItemType RequiredType;

    [Header("Visual Feedback")]
    [SerializeField] private MeshRenderer _feedbackRenderer;
    [SerializeField] private Material _defaultMaterial;
    [SerializeField] private Material _highlightMaterial;

    public bool IsOccupied { get; private set; }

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
    }

    public void Vacate()
    {
        IsOccupied = false;
    }
}