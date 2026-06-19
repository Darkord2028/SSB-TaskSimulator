using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GOAP.Editor
{
    [CustomPropertyDrawer(typeof(SerializeReferenceDropdownAttribute))]
    public class SerializeReferenceDropdownDrawer : PropertyDrawer
    {
        private static readonly Dictionary<Type, List<Type>> _typeCache = new();

        private List<Type> GetTypes(Type baseType)
        {
            if (_typeCache.TryGetValue(baseType, out var cached))
                return cached;

            var types = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Array.Empty<Type>(); } })
                .Where(t => baseType.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                .ToList();

            _typeCache[baseType] = types;
            return types;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var baseType = ((SerializeReferenceDropdownAttribute)attribute).BaseType;
            var types = GetTypes(baseType);

            var typeNames = new List<string> { "(None)" };
            typeNames.AddRange(types.Select(t => t.Name));

            // Fix: split namespace off the full type name
            var fullTypeName = property.managedReferenceFullTypename.Split(' ').LastOrDefault() ?? "";
            var simpleTypeName = fullTypeName.Split('.').LastOrDefault() ?? "";
            int currentIndex = types.FindIndex(t => t.Name == simpleTypeName) + 1;

            EditorGUI.BeginProperty(position, label, property);

            var dropdownRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            int selectedIndex = EditorGUI.Popup(dropdownRect, label.text, currentIndex, typeNames.ToArray());

            if (selectedIndex != currentIndex)
            {
                property.managedReferenceValue = selectedIndex == 0
                    ? null
                    : Activator.CreateInstance(types[selectedIndex - 1]);
            }

            if (property.managedReferenceValue != null)
            {
                float yOffset = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                var childRect = new Rect(position.x, position.y + yOffset, position.width, position.height - yOffset);
                EditorGUI.indentLevel++;
                DrawChildren(childRect, property);
                EditorGUI.indentLevel--;
            }

            EditorGUI.EndProperty();
        }

        private void DrawChildren(Rect position, SerializedProperty property)
        {
            var child = property.Copy();
            var end = property.GetEndProperty();
            float y = position.y;

            if (child.NextVisible(true))
            {
                while (!SerializedProperty.EqualContents(child, end))
                {
                    float height = EditorGUI.GetPropertyHeight(child, true);
                    EditorGUI.PropertyField(new Rect(position.x, y, position.width, height), child, true);
                    y += height + EditorGUIUtility.standardVerticalSpacing;
                    if (!child.NextVisible(false)) break;
                }
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (property.managedReferenceValue == null) return height;

            var child = property.Copy();
            var end = property.GetEndProperty();

            if (child.NextVisible(true))
            {
                while (!SerializedProperty.EqualContents(child, end))
                {
                    height += EditorGUI.GetPropertyHeight(child, true) + EditorGUIUtility.standardVerticalSpacing;
                    if (!child.NextVisible(false)) break;
                }
            }

            return height;
        }
    }
}