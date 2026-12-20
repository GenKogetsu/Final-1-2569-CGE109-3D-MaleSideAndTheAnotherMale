using System.Text;
using TMPro;
using UnityEngine;

namespace MaleSide
{
    static class BatteryDisplay
    {
        public static string Format(int percent)
        {
            if (percent <= 0)
            {
                bool dim = Time.unscaledTime % 2f >= 1f;
                return dim ? "<color=#FF505050>0%</color>" : "<color=#FF5050>0%</color>";
            }
            if (percent <= SideDirector.LowBatteryPercent)
                return $"<color=#F6D44A>{percent}%</color>";
            return $"<color=#65D66A>{percent}%</color>";
        }
    }

    public sealed class PowerUsageCanvas : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("shift"), SerializeField] SideDirector sideDirector;
        [SerializeField] TMP_Text officeUsage, phoneUsage;
        [SerializeField] string officeFormat = "USAGE {0}";
        [SerializeField] string phoneFormat = "<size=17>BATTERY   /   USAGE</size>\n<size=23>{0}</size>";
        [SerializeField] string squareSpacingTag = "<mspace=22>";
        [SerializeField] Color filledColor = Color.white;
        [SerializeField] Color emptyColor = new(.4f, .482f, .502f);
        readonly StringBuilder squares = new();
        string lastBattery;
        int lastFilled = -1, lastSegments = -1;

        void OnValidate() { lastBattery = null; lastFilled = -1; lastSegments = -1; }

        void LateUpdate()
        {
            float baseline = sideDirector.Tuning.standbyDrain;
            float usage = baseline > 0 ? sideDirector.PowerUsageMultiplier : sideDirector.PowerDrainPerSecond / .1f;
            string battery = BatteryDisplay.Format(sideDirector.BatteryPercent);
            int segments = Mathf.Clamp(Mathf.CeilToInt(1 + Mathf.Max(sideDirector.Tuning.cctvExtraDrain,
                sideDirector.Tuning.flashlightExtraDrain) / Mathf.Max(.0001f, baseline > 0 ? baseline : .1f)), 1, 8);
            int filled = Mathf.Clamp(Mathf.CeilToInt(usage), 0, segments);
            if (lastFilled == filled && lastBattery == battery && lastSegments == segments) return;
            lastFilled = filled; lastBattery = battery; lastSegments = segments;
            squares.Clear();
            squares.Append(squareSpacingTag);
            for (int i = 0; i < segments; i++)
                squares.Append(i < filled ? $"<color=#{ColorUtility.ToHtmlStringRGB(filledColor)}>■</color>" : $"<color=#{ColorUtility.ToHtmlStringRGB(emptyColor)}>□</color>");
            squares.Append("</mspace>");
            officeUsage.text = string.Format(officeFormat, squares);
            phoneUsage.text = string.Format(phoneFormat, $"{battery}   {squares}");
        }
    }
}
