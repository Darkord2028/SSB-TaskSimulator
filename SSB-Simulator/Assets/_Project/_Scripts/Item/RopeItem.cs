using UnityEngine;
using SSB;

public class RopeItem : ItemBase
{
    [Header("Rope Visuals")]
    [Tooltip("The model shown when the rope is on the ground or being carried.")]
    [SerializeField] private GameObject coiledModel;

    [Tooltip("The model shown when the rope is tied to a PlacePoint.")]
    [SerializeField] private GameObject tiedModel;

    protected override void Awake()
    {
        base.Awake();
        SetVisualState(isTied: false);
    }

    public override void OnPickedUp(Transform holdPoint)
    {
        base.OnPickedUp(holdPoint);
        SetVisualState(isTied: false);
    }

    public override void OnDropped(Vector3 dropPosition, Vector3 dropDirection, float force = 0f)
    {
        base.OnDropped(dropPosition, dropDirection, force);
        SetVisualState(isTied: false);
    }

    public override void OnPlaced(ItemPlacePoint placePoint)
    {
        base.OnPlaced(placePoint);

        if (placePoint.IsEndGoal)
        {
            SetVisualState(isTied: false);
        }
        else
        {
            SetVisualState(isTied: true);
        }
    }

    protected override void OnReset()
    {
        base.OnReset();
        SetVisualState(isTied: false);
    }

    private void SetVisualState(bool isTied)
    {
        if (coiledModel != null) coiledModel.SetActive(!isTied);
        if (tiedModel != null) tiedModel.SetActive(isTied);
    }
}