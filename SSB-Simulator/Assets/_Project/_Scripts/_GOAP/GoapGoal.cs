using System.Collections.Generic;

namespace GOAP
{
    [System.Serializable]
    public class GoapGoal
    {
        public string goalName;
        public Dictionary<string, bool> desiredState = new();
        public int priority;

        public GoapGoal(string name, Dictionary<string, bool> desiredState, int priority)
        {
            goalName = name;
            this.desiredState = desiredState;
            this.priority = priority;
        }
    }
}