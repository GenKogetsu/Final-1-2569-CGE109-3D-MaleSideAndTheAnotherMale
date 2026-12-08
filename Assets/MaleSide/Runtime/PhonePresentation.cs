using UnityEngine;

namespace MaleSide
{
    public sealed class PhonePresentation : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] CanvasGroup phoneCanvas;
        static readonly int Open = Animator.StringToHash("Open");
        static readonly int Viewing = Animator.StringToHash("Viewing");
        bool requested;
        public bool Ready => requested && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Viewing
            && !animator.IsInTransition(0);

        void Awake()
        {
            phoneCanvas.alpha = 0;
            phoneCanvas.interactable = phoneCanvas.blocksRaycasts = false;
            animator.gameObject.SetActive(true);
        }

        public void SetVisible(bool visible)
        {
            if (requested != visible)
            {
                requested = visible;
                animator.SetBool(Open, visible);
            }
            phoneCanvas.interactable = phoneCanvas.blocksRaycasts = Ready;
        }
    }
}
