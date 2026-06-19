using UnityEngine;

namespace GOAP
{
    public enum ActionStatus
    {
        Running,
        Success,
        Failed
    }
    public interface IActionStrategy
    {
        bool CanRun(GoapAgent agent);
        void OnStart(GoapAgent agent);
        ActionStatus OnUpdate(GoapAgent agent);
        void OnEnd(GoapAgent agent);
    }
}