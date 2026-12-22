using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MaleSide.Editor
{
    [CustomPropertyDrawer(typeof(CreditMember))]
    public sealed class CreditMemberDrawer : PropertyDrawer
    {
        CreditsDataSO[] credits;

        CreditsDataSO FindCredits(CreditsPositionSO position)
        {
            credits ??= AssetDatabase.FindAssets("t:CreditsDataSO")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<CreditsDataSO>)
                .ToArray();
            return credits.FirstOrDefault(data => data && data.positions.Contains(position));
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var data = property.serializedObject.targetObject is CreditsPositionSO role ? FindCredits(role) : null;
            using var scope = new EditorGUI.PropertyScope(position, label, property);
            using var change = new EditorGUI.ChangeCheckScope();
            int selected = property.intValue;
            if (data)
            {
                var names = new List<GUIContent> { new("None") };
                var values = new List<int> { (int)CreditMember.None };
                foreach (var person in data.members)
                {
                    if (!person || values.Contains((int)person.member)) continue;
                    names.Add(new GUIContent(person.name));
                    values.Add((int)person.member);
                }
                if (!values.Contains(selected))
                {
                    names.Add(new GUIContent($"Missing ({(CreditMember)selected})"));
                    values.Add(selected);
                }
                selected = EditorGUI.IntPopup(position, scope.content, selected, names.ToArray(), values.ToArray());
            }
            else
            {
                selected = (int)(CreditMember)EditorGUI.EnumPopup(position, scope.content, (CreditMember)selected);
            }
            if (change.changed) property.intValue = selected;
        }
    }
}
