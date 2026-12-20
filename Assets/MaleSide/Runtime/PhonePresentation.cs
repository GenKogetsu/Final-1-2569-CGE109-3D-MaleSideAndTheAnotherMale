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
        const float RaiseDuration = .45f;
        const float LowerDuration = .3f;
        RectTransform phoneFrame;
        CanvasGroup liveFeed;
        Image screenDimmer;
        float progress;
        bool requested;
        public bool Ready => requested && progress >= 1;

        void Awake()
        {
            if (previewModel) restRotation = previewModel.localRotation;
            phoneFrame = animator.transform.Find("Phone Frame") as RectTransform;
            var border = animator.transform.Find("Phone Frame/Feed Border") as RectTransform;
            var feed = border ? border.Find("Live Feed") : null;
            if (feed) feed.TryGetComponent(out liveFeed);
            if (border)
            {
                screenDimmer = new GameObject("Low Battery Dimmer", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                screenDimmer.raycastTarget = false;
                screenDimmer.color = new Color(0, 0, 0, .15f);
                screenDimmer.enabled = false;
                var rect = screenDimmer.rectTransform;
                rect.SetParent(phoneFrame, false);
                rect.anchorMin = border.anchorMin;
                rect.anchorMax = border.anchorMax;
                rect.pivot = border.pivot;
                rect.sizeDelta = border.sizeDelta;
                rect.anchoredPosition = border.anchoredPosition;
            }
            animator.enabled = false;
            ApplyPose();
            phoneCanvas.interactable = phoneCanvas.blocksRaycasts = false;
            animator.gameObject.SetActive(true);
        }

        void Update()
        {
            float target = requested ? 1 : 0;
            float duration = requested ? RaiseDuration : LowerDuration;
            progress = Mathf.MoveTowards(progress, target, Time.deltaTime / duration);
            ApplyPose();
            phoneCanvas.interactable = phoneCanvas.blocksRaycasts = Ready;
        }

        public void SetVisible(bool visible, bool lowBattery)
        {
            requested = visible;
            if (screenDimmer) screenDimmer.enabled = lowBattery;
        }

        void ApplyPose()
        {
            float lift = Mathf.SmoothStep(0, 1, progress);
            if (deskPhone) deskPhone.enabled = progress <= 0;
            if (previewModel)
                previewModel.localRotation = Quaternion.Euler(32 * (1 - lift), 0, 0) * restRotation;
            if (phoneFrame)
            {
                var position = phoneFrame.anchoredPosition;
                position.y = Mathf.Lerp(-1000, 0, lift);
                phoneFrame.anchoredPosition = position;
                float scale = Mathf.Lerp(.68f, 1, lift);
                phoneFrame.localScale = new Vector3(scale, scale, 1);
                phoneFrame.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-12, 0, lift));
            }
            phoneCanvas.alpha = Mathf.Clamp01(progress / .25f);
            if (liveFeed) liveFeed.alpha = progress > 0 ? 1 : 0;
        }
    }
}
