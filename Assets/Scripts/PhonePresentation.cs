using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class PhonePresentation : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] CanvasGroup phoneCanvas;
        [SerializeField] Transform previewModel;
        [SerializeField] Renderer deskPhone;
        Quaternion restRotation;
        const float RaiseDuration = .225f;
        const float LowerDuration = .1875f;
        RectTransform phoneFrame;
        static readonly int Open = Animator.StringToHash("Open");
        static readonly int Viewing = Animator.StringToHash("Base Layer.Viewing");
        static readonly int Closed = Animator.StringToHash("Base Layer.Closed");
        Image screenDimmer;
        float progress;
        bool requested;
        public bool Ready => requested && animator.GetCurrentAnimatorStateInfo(0).fullPathHash == Viewing && !animator.IsInTransition(0);

        public bool IsSettled(bool visible)
        {
            return requested == visible && animator.isInitialized && !animator.IsInTransition(0)
                && animator.GetCurrentAnimatorStateInfo(0).fullPathHash == (visible ? Viewing : Closed);
        }

        void Awake()
        {
            if (previewModel) restRotation = previewModel.localRotation;
            phoneFrame = animator.transform.Find("Phone Frame/Telephone Mask") as RectTransform;
            var border = phoneFrame ? phoneFrame.Find("Live Feed") as RectTransform : null;
            if (border)
            {
                screenDimmer = new GameObject("Low Battery Dimmer", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                screenDimmer.raycastTarget = false;
                screenDimmer.color = new Color(0, 0, 0, .15f);
                screenDimmer.enabled = false;
                var rect = screenDimmer.rectTransform;
                rect.SetParent(phoneFrame, false);
                rect.SetSiblingIndex(border.GetSiblingIndex() + 1);
                rect.anchorMin = border.anchorMin;
                rect.anchorMax = border.anchorMax;
                rect.pivot = border.pivot;
                rect.sizeDelta = border.sizeDelta;
                rect.anchoredPosition = border.anchoredPosition;
            }
            ApplyPreviewPose();
            phoneCanvas.interactable = phoneCanvas.blocksRaycasts = false;
            animator.gameObject.SetActive(true);
            animator.enabled = true;
            animator.SetBool(Open, false);
        }

        void Update()
        {
            float target = requested ? 1 : 0;
            float duration = requested ? RaiseDuration : LowerDuration;
            progress = Mathf.MoveTowards(progress, target, Time.deltaTime / duration);
            ApplyPreviewPose();
            phoneCanvas.interactable = phoneCanvas.blocksRaycasts = Ready;
        }

        public void SetVisible(bool visible, bool lowBattery)
        {
            requested = visible;
            animator.SetBool(Open, visible);
            if (screenDimmer) screenDimmer.enabled = lowBattery;
        }

        void ApplyPreviewPose()
        {
            float lift = Mathf.SmoothStep(0, 1, progress);
            if (deskPhone) deskPhone.enabled = progress <= 0;
            if (previewModel)
                previewModel.localRotation = Quaternion.Euler(32 * (1 - lift), 0, 0) * restRotation;
        }
    }
}
