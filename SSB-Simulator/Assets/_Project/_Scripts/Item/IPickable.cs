using UnityEngine;

public interface IPickable
{
    bool CanPickUp { get; }
    void OnPickedUp(Transform holdPoint);
    void OnDropped(Vector3 dropPosition, Vector3 dropDirection, float force = 0f);
    void OnPlaced(Vector3 position, Quaternion rotation);
}
