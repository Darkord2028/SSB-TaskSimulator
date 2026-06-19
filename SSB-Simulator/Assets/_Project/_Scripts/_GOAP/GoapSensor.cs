using UnityEngine;

namespace GOAP
{
    public abstract class GoapSensor : MonoBehaviour
    {
        protected GoapAgent agent;

        protected virtual void Awake() => agent = GetComponent<GoapAgent>();

        public abstract void UpdateState();
    }
}