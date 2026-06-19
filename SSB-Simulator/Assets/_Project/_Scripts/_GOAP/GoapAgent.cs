using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GOAP
{
    public class GoapAgent : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private GoapActionData[] _actionAssets;

        [Header("Scene Refereces")]
        [SerializeField] private Transform itemHoldPosition;

        private PlayerCommandGiver player;

        public BotController BotController { get; private set; }
        public WorldState worldState { get; private set; } = new();
        public Blackboard blackboard { get; private set; } = new();

        private List<GoapActionInstance> _actions = new();
        private List<GoapSensor> _sensors = new();
        private List<GoapGoal> _goals = new();

        private Queue<GoapActionInstance> _currentPlan;

        private GoapActionInstance _currentAction;
        private GoapGoal _currentGoal;

        public string CurrentGoalName => _currentGoal?.goalName;
        
        public Transform ItemHoldTransform => itemHoldPosition;

        void Awake()
        {
            BotController = GetComponentInChildren<BotController>();
            RegisterActions();
            _sensors.AddRange(GetComponents<GoapSensor>());
        }

        private void Update()
        {
            if (_currentGoal == null && _goals.Count > 0)
            {
                var best = EvaluateBestGoal();
                if (best != null) SetGoal(best);
                return;
            }

            if (_currentPlan == null || (_currentPlan.Count == 0 && _currentAction == null))
            {
                return;
            }

            if (_currentAction == null)
            {
                _currentAction = _currentPlan.Dequeue();
                _currentAction.OnStart(this);
            }

           var status = _currentAction.OnUpdate(this);
            switch (status)
            {
                case ActionStatus.Success:
                _currentAction.OnEnd(this);
                Debug.Log($"[GOAP] Action succeeded: {_currentAction.Data.name}, remaining plan: {_currentPlan.Count}, effects: {_currentAction.Effects.Count}");
                foreach (var effect in _currentAction.Effects)
                    worldState.Set(effect.Key, effect.Value);
                _currentAction = null;

                if (_currentPlan.Count == 0)
                {
                    Debug.Log($"[GOAP] Goal achieved: {_currentGoal.goalName}");
                    _currentGoal = null;
                    blackboard.Clear();
                }
                break;

            case ActionStatus.Failed:
                Debug.Log($"[GOAP] Action FAILED: {_currentAction.Data.name}");
                _currentAction.OnEnd(this);
                _currentAction = null;
                Replan();
                break;
            }
        }

        private void RegisterActions()
        {
            foreach (var data in _actionAssets)
            {
                if (data.strategy != null)
                {
                    _actions.Add(new GoapActionInstance(data, data.strategy));
                }
                else
                {
                    Debug.LogWarning($"[GOAP] No strategy assigned on: {data.name}");
                }
            }
        }

        public void SetGoal(GoapGoal goal)
        {
            if (_currentAction != null)
            {
                _currentAction.OnEnd(this);
                _currentAction = null;
            }

            _currentGoal = goal;
            UpdateSensors();

            _currentPlan = GoapPlanner.Plan(this, worldState, goal, _actions);

            if (_currentPlan == null || _currentPlan.Count == 0)
            {
                Debug.LogWarning($"[Goap] No plan found for goal: {goal.goalName}");
                _currentGoal = null;
            }
        }

        public void AddGoal(GoapGoal goal) => _goals.Add(goal);
        public void RemoveGoal(string name) => _goals.RemoveAll(g => g.goalName == name);

        public void UpdateBlackboardAndContinue(string key, object value)
        {
            blackboard.Set(key, value);
        }

        private GoapGoal EvaluateBestGoal()
        {
            UpdateSensors();
            return _goals
                .Where(g => !worldState.MeetsConditions(g.desiredState))
                .OrderByDescending(g => g.priority)
                .FirstOrDefault();
        }

        public void Replan()
        {
            if (_currentGoal == null) return;

            if (_currentAction != null)
            {
                _currentAction.OnEnd(this);
                _currentAction = null;
            }

            UpdateSensors();
            _currentPlan = GoapPlanner.Plan(this, worldState, _currentGoal, _actions);

            if (_currentPlan == null || _currentPlan.Count == 0)
            {
                Debug.LogWarning($"[GOAP] Replan failed for: {_currentGoal.goalName}");
                _currentGoal = null;
            }
        }

        private void UpdateSensors()
        {
            foreach (var sensor in _sensors)
            {
                sensor.UpdateState();
            }
        }

        public void SetPlayer(PlayerCommandGiver player)
        {
            this.player = player;
        }

        public PlayerCommandGiver GetPlayer()
        {
            return player;
        }

        public GoapGoal GetCurrentGoal()
        {
            return _currentGoal;
        }

    }
}