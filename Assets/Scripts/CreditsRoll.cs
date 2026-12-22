using System.Collections.Generic;
using Kogetsu.Library.Attribute;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class CreditsRoll : MonoBehaviour
    {
        [EditOnInspector, SerializeField] CreditsDataSO data;
        [SerializeField] RectTransform viewport, rollTemplate;
        [SerializeField] TMP_Text title, heading, fullName, studentId;
        [SerializeField] List<string> specialThanksNames = new();
        RectTransform roll;
        float startDelay, endDelay;
        internal System.Action Finished;

        void OnEnable()
        {
            if (!data) return;
            roll = Instantiate(rollTemplate, viewport, false);
            var opening = data.opening;
            if (opening)
            {
                AddLine(title, opening.title, opening.titleStyle);
                AddSection(opening.teamTitle, opening.teamStyle, null);
            }
            foreach (var position in data.positions)
            {
                if (!position || string.IsNullOrWhiteSpace(position.title) ||
                    position.members == null || position.members.Count == 0) continue;
                AddSection(position.title, position.style, position.members);
            }
            if (specialThanksNames.Count > 0)
                AddSpecialThanksSection("SPECIAL THANKS", new CreditsSectionStyle());
            LayoutRebuilder.ForceRebuildLayoutImmediate(roll);
            roll.anchoredPosition = Vector2.down * (viewport.rect.height * .12f);
            startDelay = data.startDelay;
            endDelay = data.endDelay;
        }

        void AddSection(string sectionTitle, CreditsSectionStyle style, List<CreditMember> assigned)
        {
            if (string.Equals(sectionTitle, "SPECIAL THANKS", System.StringComparison.OrdinalIgnoreCase))
            {
                AddSpecialThanksSection(sectionTitle, style);
                return;
            }

            bool first = true;
            foreach (var person in data.members)
            {
                if (!person || person.member == CreditMember.None || string.IsNullOrWhiteSpace(person.fullName)) continue;
                if (assigned != null && !assigned.Contains(person.member)) continue;
                if (first)
                {
                    AddLine(heading, sectionTitle, style.title, style.sectionSpacing);
                    first = false;
                }
                AddLine(fullName, person.fullName, style.fullName, style.memberSpacing);
                AddLine(studentId, person.studentId, style.studentId, 10);
            }
        }

        void AddSpecialThanksSection(string sectionTitle, CreditsSectionStyle style)
        {
            bool first = true;
            foreach (var name in specialThanksNames)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                if (first)
                {
                    AddLine(heading, sectionTitle, style.title, style.sectionSpacing);
                    first = false;
                }
                AddLine(fullName, name, style.fullName, style.memberSpacing);
            }
        }

        void AddLine(TMP_Text template, string value, CreditsTextStyle style, float spacing = 0)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            var line = Instantiate(template, roll, false);
            line.name = template.name;
            line.text = value;
            if (style.font) line.font = style.font;
            line.fontSize = style.size;
            line.color = style.color;
            var margin = line.margin;
            margin.y = spacing;
            line.margin = margin;
        }

        void Update()
        {
            if (data && roll && roll.childCount > 0)
            {
                float delta = Time.unscaledDeltaTime;
                if (startDelay > 0)
                {
                    startDelay -= delta;
                    return;
                }
                if (roll.anchoredPosition.y < roll.rect.height)
                {
                    roll.anchoredPosition += Vector2.up * (Mathf.Max(1, data.speed) * delta);
                    return;
                }
                endDelay -= delta;
                if (endDelay > 0) return;
            }
            Finished?.Invoke();
        }

        void OnDisable()
        {
            if (roll) Destroy(roll.gameObject);
        }
    }
}
