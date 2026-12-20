using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class AchievementToast : MonoBehaviour
    {
        [SerializeField] Image toast;
        [SerializeField] Sprite[] deathMilestones;
        [SerializeField, Min(.1f)] float slideDuration = .45f;
        [SerializeField, Min(0)] float displayDuration = 5f;
        static readonly int[] thresholds = { 20, 50, 100, 150, 200 };
        public static int DeathCount { get; private set; }
        Vector2 shownPosition;
        Coroutine playback;
        readonly Queue<Sprite> pending = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetRun() => DeathCount = 0;

        void Awake()
        {
            shownPosition = toast.rectTransform.anchoredPosition;
            toast.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            if (playback != null) StopCoroutine(playback);
            playback = null;
            pending.Clear();
            toast.gameObject.SetActive(false);
        }

        public void RecordDeath()
        {
            DeathCount++;
            for (int i = 0; i < thresholds.Length; i++)
            {
                if (DeathCount != thresholds[i]) continue;
                pending.Enqueue(deathMilestones[i]);
                if (playback == null) playback = StartCoroutine(ShowQueue());
                break;
            }
        }

        IEnumerator ShowQueue()
        {
            while (pending.Count > 0)
                yield return Show(pending.Dequeue());
            playback = null;
        }

        IEnumerator Show(Sprite sprite)
        {
            toast.sprite = sprite;
            toast.gameObject.SetActive(true);
            var rect = toast.rectTransform;
            Vector2 hidden = shownPosition + Vector2.right * (rect.rect.width - shownPosition.x);
            yield return Slide(hidden, shownPosition, 0, 1);
            yield return new WaitForSecondsRealtime(displayDuration);
            yield return Slide(shownPosition, hidden, 1, 0);
            toast.gameObject.SetActive(false);
        }

        IEnumerator Slide(Vector2 from, Vector2 to, float fromAlpha, float toAlpha)
        {
            float elapsed = 0;
            while (elapsed < slideDuration)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / slideDuration);
                toast.rectTransform.anchoredPosition = Vector2.Lerp(from, to, t);
                toast.canvasRenderer.SetAlpha(Mathf.Lerp(fromAlpha, toAlpha, t));
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            toast.rectTransform.anchoredPosition = to;

            toast.canvasRenderer.SetAlpha(toAlpha);
        }
    }
}




