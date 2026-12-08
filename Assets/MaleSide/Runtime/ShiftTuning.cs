using UnityEngine;

namespace MaleSide
{
    [CreateAssetMenu(menuName = "Male Side/Shift Tuning")]
    public sealed class ShiftTuning : ScriptableObject
    {
        public const int StartHour = 9, EndHour = 16, FinalSide = 7;
        [Min(1)] public float secondsPerHour = 60;
        [Min(0)] public float hourlyIntervalIncrease = .11f;
        [Min(0)] public float sideIntervalIncrease = .12f;
        [Min(0)] public float hourlySpeedIncrease = .05f;
        [Min(0)] public float sideSpeedIncrease = .07f;
        [Min(0)] public float hourlyRollBonus = .025f;
        [Min(0)] public float sideRollBonus = .035f;
        [Min(0)] public float standbyDrain = .10f;
        [Min(0)] public float cctvExtraDrain = .26f;
        [Min(0)] public float flashlightExtraDrain = .12f;
        [Min(0)] public float shockCost = 2;

        public float Interval(float basis, int hour, int side) =>
            basis / ((1 + (hour - StartHour) * hourlyIntervalIncrease) * (1 + (side - 1) * sideIntervalIncrease));

        public float Speed(float basis, int hour, int side) =>
            basis * (1 + (hour - StartHour) * hourlySpeedIncrease) * (1 + (side - 1) * sideSpeedIncrease);

        public float MovementThreshold(float threshold, int hour, int side) =>
            Mathf.Clamp01(threshold - (hour - StartHour) * hourlyRollBonus - (side - 1) * sideRollBonus);
    }
}
