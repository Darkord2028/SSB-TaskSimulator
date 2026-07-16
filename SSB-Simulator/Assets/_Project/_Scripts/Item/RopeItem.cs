using UnityEngine;
using SSB;
using System;
using System.Collections.Generic;

public enum RopeType { TwoHoops, TwoHoopsShort, U, Circular, Coiled, PlankHolder, Wrapped, End }

[Serializable]
public struct RopeModelMapping
{
    public RopeType ropeType;
    public GameObject model;
}

public class RopeItem : ItemBase
{
    [Header("Rope Visuals")]
    [Tooltip("The model shown when the rope is on the ground, being carried, or at the end goal.")]
    [SerializeField] private GameObject coiledModel;

    [Tooltip("Map each RopeType to its specific 3D tied model here.")]
    [SerializeField] private List<RopeModelMapping> tiedModels;

    protected override void Awake()
    {
        base.Awake();
        SetCoiledState();
    }

    public override void OnPickedUp(Transform holdPoint)
    {
        base.OnPickedUp(holdPoint);
        SetCoiledState();
    }

    public override void OnDropped(Vector3 dropPosition, Vector3 dropDirection, float force = 0f)
    {
        base.OnDropped(dropPosition, dropDirection, force);
        SetCoiledState();
    }

    public override void OnPlaced(ItemPlacePoint placePoint)
    {
        base.OnPlaced(placePoint);

        if (placePoint.IsEndGoal)
        {
            SetCoiledState();
        }
        else
        {
            SetTiedState(placePoint.RopeType);
        }
    }

    protected override void OnReset()
    {
        base.OnReset();
        SetCoiledState();
    }

    #region Visual State Management

    private void SetCoiledState()
    {
        foreach (var mapping in tiedModels)
        {
            if (mapping.model != null)
                mapping.model.SetActive(false);
        }

        if (coiledModel != null) coiledModel.SetActive(true);
    }

    private void SetTiedState(RopeType targetType)
    {
        if (coiledModel != null) coiledModel.SetActive(false);

        foreach (var mapping in tiedModels)
        {
            if (mapping.model != null)
            {
                mapping.model.SetActive(mapping.ropeType == targetType);
            }
        }
    }

    #endregion
}