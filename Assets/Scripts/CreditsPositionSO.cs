using System.Collections.Generic;
using UnityEngine;

namespace MaleSide
{
    [CreateAssetMenu(menuName = "Male Side/Credits/Position")]
    public sealed class CreditsPositionSO : ScriptableObject
    {
        [NaughtyAttributes.ReadOnly] public string title;
        public List<CreditMember> members = new();
        public CreditsSectionStyle style = new();
    }
}
