using UnityEngine;

namespace MaleSide
{
    public sealed class PhonePresentation : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] CanvasGroup phoneCanvas;
        const float RaiseDuration = .45f;
        const float LowerDuration = .3f;
        RectTransform phoneFrame;
        CanvasGroup liveFeed;
        float progress;
        bool requested;
        public bool Ready => requested && progress >= 1;

        void Awake()
        {
            phoneFrame = animator.transform.Find("Phone Frame") as RectTransform;
            var feed = animator.transform.Find("Phone Frame/Feed Border/Live Feed");
            if (feed) feed.TryGetComponent(out liveFeed);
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

        public void SetVisible(bool visible)
        {
            requested = visible;
        }

        void ApplyPose()
        {
            if (phoneFrame)
            {
                var position = phoneFrame.anchoredPosition;
                position.y = Mathf.Lerp(-1000, 0, progress);
                phoneFrame.anchoredPosition = position;
                phoneFrame.localScale = new Vector3(Mathf.Lerp(.82f, 1, progress),
                    Mathf.Lerp(.82f, 1, progress), 1);
                phoneFrame.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-9, 0, progress));
            }
            phoneCanvas.alpha = Mathf.Clamp01((progress - .66f) / .34f);
            if (liveFeed) liveFeed.alpha = progress > 0 ? 1 : 0;
        }
    }
}
