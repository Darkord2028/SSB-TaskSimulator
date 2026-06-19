using System.Collections.Generic;
using System.Linq;

namespace GOAP
{
    public static class GoapPlanner
    {
        private class Node
        {
            public WorldState State;
            public GoapActionInstance Action;
            public Node Parent;
            public float Cost;
        }

        public static Queue<GoapActionInstance> Plan(GoapAgent agent, WorldState currentState, GoapGoal goal, List<GoapActionInstance> availableActions)
        {
            var leaves = new List<Node>();
            var startNode = new Node { State = currentState.Clone(), Cost = 0 };

            if (BuildGraph(startNode, leaves, availableActions, goal, agent))
            {
                // finding the cheapest leaves
                var cheapest = leaves.OrderBy(n => n.Cost).First();

                // Reconstructing the path
                var result = new List<GoapActionInstance>();
                var current = cheapest;
                while (current.Action != null)
                {
                    result.Add(current.Action);
                    current = current.Parent;
                }

                result.Reverse();
                return new Queue<GoapActionInstance>(result);
            }

            return null;
        }

        private static bool BuildGraph(
            Node parent,
            List<Node> leaves,
            List<GoapActionInstance> actions,
            GoapGoal goal,
            GoapAgent agent)
        {
            bool foundPath = false;

            foreach (var action in actions)
            {
                if (!parent.State.MeetsConditions(action.Preconditions))
                    continue;

                if (!action.IsValid(agent))
                    continue;

                // Apply effects
                var newState = parent.State.Clone();
                foreach (var effect in action.Effects)
                    newState.Set(effect.Key, effect.Value);

                var node = new Node
                {
                    State = newState,
                    Action = action,
                    Parent = parent,
                    Cost = parent.Cost + action.Cost
                };

                if (newState.MeetsConditions(goal.desiredState))
                {
                    leaves.Add(node);
                    foundPath = true;
                }
                else
                {
                    // Recurse — exclude current action to prevent loops
                    var remaining = actions.Where(a => a != action).ToList();
                    if (BuildGraph(node, leaves, remaining, goal, agent))
                        foundPath = true;
                }
            }

            return foundPath;
        }


    }
}