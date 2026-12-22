using UnityEngine;

namespace MaleSide
{
    [CreateAssetMenu(menuName = "Male Side/Credits/Member")]
    public sealed class CreditsMemberSO : ScriptableObject
    {
        [HideInInspector] public CreditMember member;
#if UNITY_EDITOR
        [HideInInspector] public string memberGuid;
#endif
        public string fullName;
        public string studentId;
    }
}
