using UnityEngine;

namespace GOAP
{
    public interface IItem
    {
        string ItemName { get; }
        void OnPickedUp(GoapAgent agent);
    }
}