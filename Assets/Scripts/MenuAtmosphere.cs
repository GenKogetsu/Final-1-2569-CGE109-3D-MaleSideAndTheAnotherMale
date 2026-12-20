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
        [Header("Atmosphere")]
        [SerializeField] float warningBaseIntensity = 18f, warningPulseIntensity = 2f, warningPulseSpeed = 1.7f;
        [SerializeField] float scanSpeed = 28f, scanDistance = 900f;
        [SerializeField] float recordingBaseAlpha = .65f, recordingPulseAlpha = .35f, recordingPulseSpeed = 2f;
        [SerializeField] int startHour = 9, durationHours = 7;
        [SerializeField] string timecodeFormat = "CAM 09   /   {0:00}:{1:00}:{2:00}";
        float elapsed;
        int lastSecond = -1;

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (warningLight) warningLight.intensity = warningBaseIntensity + Mathf.Sin(elapsed * warningPulseSpeed) * warningPulseIntensity;
            if (scan) scan.anchoredPosition = new Vector2(0, -Mathf.Repeat(elapsed * scanSpeed, Mathf.Max(.01f, scanDistance)));
            if (recording) recording.alpha = recordingBaseAlpha + recordingPulseAlpha * Mathf.Sin(elapsed * recordingPulseSpeed);
            int second = Mathf.Min(Mathf.FloorToInt(elapsed), durationHours * 3600);
            if (timecode && second != lastSecond)
            {
                lastSecond = second;
                timecode.text = string.Format(timecodeFormat, startHour + second / 3600, second / 60 % 60, second % 60);
            }
        }
    }
}
