using System.Text;
using TMPro;
using UnityEngine;

namespace MaleSide
{
    public sealed class PowerUsageCanvas : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("shift"), SerializeField] SideDirector sideDirector;
        [SerializeField] TMP_Text officeUsage, phoneUsage;
        [SerializeField] string officeFormat = "USAGE   {0}";
        [SerializeField] string phoneFormat = "<size=17>BATTERY   /   USAGE</size>\n<size=23>{0}</size>";
        [SerializeField] string squareSpacingTag = "<mspace=22>";
        [SerializeField] Color filledColor = Color.white;
        [SerializeField] Color emptyColor = new(.4f, .482f, .502f);
        readonly StringBuilder squares = new();
        string lastUsage;
        int lastBattery = -1, lastSegments = -1;

        void OnValidate() { lastUsage = null; lastBattery = -1; lastSegments = -1; }

        void LateUpdate()
        {
            float baseline = sideDirector.Tuning.standbyDrain;
            float usage = baseline > 0 ? sideDirector.PowerUsageMultiplier : sideDirector.PowerDrainPerSecond / .1f;
            string rate = baseline > 0 ? $"x{usage:0.0}" : $"{sideDirector.PowerDrainPerSecond:0.##}%/s";
            int battery = sideDirector.BatteryPercent;
            int segments = Mathf.Clamp(Mathf.CeilToInt(1 + Mathf.Max(sideDirector.Tuning.cctvExtraDrain,
                sideDirector.Tuning.flashlightExtraDrain) / Mathf.Max(.0001f, baseline > 0 ? baseline : .1f)), 1, 8);
            if (lastUsage == rate && lastBattery == battery && lastSegments == segments) return;
            lastUsage = rate; lastBattery = battery; lastSegments = segments;
            int filled = Mathf.Clamp(Mathf.CeilToInt(usage), 0, segments);
            squares.Clear();
            squares.Append(squareSpacingTag);
            for (int i = 0; i < segments; i++)
                squares.Append(i < filled ? $"<color=#{ColorUtility.ToHtmlStringRGB(filledColor)}>■</color>" : $"<color=#{ColorUtility.ToHtmlStringRGB(emptyColor)}>□</color>");
            squares.Append("</mspace>");
            officeUsage.text = string.Format(officeFormat, squares);
            phoneUsage.text = string.Format(phoneFormat, $"{battery}%   {squares}");
        }
    }
}
