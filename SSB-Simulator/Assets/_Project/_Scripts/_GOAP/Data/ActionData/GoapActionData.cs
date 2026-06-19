using System.Collections.Generic;
using UnityEngine;

namespace GOAP
{
    [CreateAssetMenu(fileName = "GoapAction", menuName = "GOAP/Action")]
    public class GoapActionData : ScriptableObject
    {
        public float cost = 1f;

        [Header("Strategy")]
        [SerializeReference]
        [SerializeReferenceDropdown(typeof(IActionStrategy))]
        public IActionStrategy strategy;

        [Header("World State")]
        public StateCondition[] preconditions;
        public StateCondition[] effects;
    }

    [System.Serializable]
    public struct StateCondition
    {
        public string key;
        public bool value;
    }
}