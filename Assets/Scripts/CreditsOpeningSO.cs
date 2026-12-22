using UnityEngine;

namespace MaleSide
{
    [CreateAssetMenu(menuName = "Male Side/Credits/Opening")]
    public sealed class CreditsOpeningSO : ScriptableObject
    {
        public string title = "CREDITS";
        public CreditsTextStyle titleStyle = new(56, new Color32(245, 239, 228, 255));
        public string teamTitle = "OUR TEAM";
        public CreditsSectionStyle teamStyle = new() { sectionSpacing = 48 };
    }
}
