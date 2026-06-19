using System.Collections.Generic;
using System.Linq;

namespace GOAP
{
    public class GoapActionInstance
    {
        public GoapActionData Data { get; }
        public IActionStrategy Strategy { get; }

        public float Cost => Data.cost;
        public Dictionary<string, bool> Preconditions { get; }
        public Dictionary<string, bool> Effects { get; }

        public GoapActionInstance(GoapActionData data, IActionStrategy strategy)
        {
            Data = data;
            Strategy = strategy;
            Preconditions = data.preconditions.ToDictionary(c => c.key, c => c.value);
            Effects = data.effects.ToDictionary(c => c.key, c => c.value);
        }

        public bool IsValid(GoapAgent agent) => Strategy.CanRun(agent);
        public void OnStart(GoapAgent agent) => Strategy.OnStart(agent);
        public ActionStatus OnUpdate(GoapAgent agent) => Strategy.OnUpdate(agent);
        public void OnEnd(GoapAgent agent) => Strategy.OnEnd(agent);
    }
}