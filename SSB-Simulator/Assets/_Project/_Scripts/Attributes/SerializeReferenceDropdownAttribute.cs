using System;
using UnityEngine;

namespace GOAP
{
    public class SerializeReferenceDropdownAttribute : PropertyAttribute
    {
        public Type BaseType { get; }

        public SerializeReferenceDropdownAttribute(Type baseType)
        {
            BaseType = baseType;
        }
    }
}