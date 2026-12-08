using TMPro;
using UnityEngine;

namespace MaleSide
{
    public sealed class MenuAtmosphere : MonoBehaviour
    {
        [SerializeField] Light warningLight;
        [SerializeField] RectTransform scan;
        [SerializeField] TMP_Text timecode;
        [SerializeField] CanvasGroup recording;
        float elapsed;
        int lastSecond = -1;

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (warningLight) warningLight.intensity = 18f + Mathf.Sin(elapsed * 1.7f) * 2f;
            if (scan) scan.anchoredPosition = new Vector2(0, -Mathf.Repeat(elapsed * 28, 900));
            if (recording) recording.alpha = .65f + .35f * Mathf.Sin(elapsed * 2);
            int second = Mathf.Min(Mathf.FloorToInt(elapsed), 7 * 3600);
            if (timecode && second != lastSecond)
            {
                lastSecond = second;
                timecode.text = $"CAM 09   /   {9 + second / 3600:00}:{second / 60 % 60:00}:{second % 60:00}";
            }
        }
    }
}
