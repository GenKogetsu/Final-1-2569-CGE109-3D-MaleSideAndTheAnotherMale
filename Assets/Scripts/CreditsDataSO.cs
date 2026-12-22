using System.Collections.Generic;
using Kogetsu.Library.Attribute;
using TMPro;
using UnityEngine;

namespace MaleSide
{
    [System.Serializable]
    public class CreditsTextStyle
    {
        public TMP_FontAsset font;
        [Min(1)] public float size;
        public Color color;

        public CreditsTextStyle(float size, Color color)
        {
            this.size = size;
            this.color = color;
        }
    }

    [System.Serializable]
    public class CreditsSectionStyle
    {
        public CreditsTextStyle title = new(24, new Color32(232, 111, 106, 255));
        public CreditsTextStyle fullName = new(34, new Color32(245, 239, 228, 255));
        public CreditsTextStyle studentId = new(20, new Color32(180, 183, 196, 255));
        [Min(0)] public float sectionSpacing = 100;
        [Min(0)] public float memberSpacing = 32;
    }

    [CreateAssetMenu(menuName = "Male Side/Credits/Data")]
    public sealed class CreditsDataSO : ScriptableObject
    {
        [EditOnInspector] public List<CreditsMemberSO> members = new();
        [EditOnInspector] public List<CreditsPositionSO> positions = new();
        [EditOnInspector] public CreditsOpeningSO opening;

        [Header("Scroll")]
        [Min(1)] public float speed = 64;
        [Min(0)] public float startDelay = 1.5f;
        [Min(0)] public float endDelay = .4f;
    }
}
