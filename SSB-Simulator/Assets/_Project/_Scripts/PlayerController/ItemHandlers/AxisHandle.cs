using UnityEngine;

public enum PlacementAxis { X, Y, Z }

public class AxisHandle : MonoBehaviour
{
    public PlacementAxis Axis { get; private set; }

    private static readonly Color[] AxisColors = {
        new Color(1f, 0.2f, 0.2f), // Red - X
        new Color(0.2f, 1f, 0.2f), // Green - Y
        new Color(0.3f, 0.3f, 1f)  // Blue - Z
    };

    private static readonly Color[] AxisHighlightColors = {
        new Color(1f, 0.6f, 0.6f),
        new Color(0.6f, 1f, 0.6f),
        new Color(0.6f, 0.6f, 1f)
    };

    private MeshRenderer _renderer;
    private Material _mat;

    public void Init(PlacementAxis axis, float length, float thickness, Vector3 boundsExtents)
    {
        Axis = axis;
        name = $"Handle_{axis}";
        gameObject.tag = "Untagged";

        transform.localScale = axis switch
        {
            PlacementAxis.X => new Vector3(length, thickness, thickness),
            PlacementAxis.Y => new Vector3(thickness, length, thickness),
            PlacementAxis.Z => new Vector3(thickness, thickness, length),
            _ => Vector3.one
        };

        // Offset past the item's bounds so handle is always visible
        float boundsOffset = axis switch
        {
            PlacementAxis.X => boundsExtents.x,
            PlacementAxis.Y => boundsExtents.y,
            PlacementAxis.Z => boundsExtents.z,
            _ => 0f
        };
        transform.localPosition = GetLocalAxisDirection() * (boundsOffset + length * 0.5f);

        _renderer = GetComponent<MeshRenderer>();
        _mat = new Material(Shader.Find("Unlit/Color"))
        {
            color = AxisColors[(int)axis]
        };
        _renderer.material = _mat;
        _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
    }

    public void SetHighlighted(bool on)
    {
        if (_mat != null)
            _mat.color = on ? AxisHighlightColors[(int)Axis] : AxisColors[(int)Axis];
    }

    public Vector3 GetLocalAxisDirection()
    {
        return Axis switch
        {
            PlacementAxis.X => Vector3.right,
            PlacementAxis.Y => Vector3.up,
            PlacementAxis.Z => Vector3.forward,
            _ => Vector3.zero
        };
    }

    private void OnDestroy()
    {
        if (_mat != null)
            Destroy(_mat);
    }
}