using UnityEngine;

namespace MaleSide
{
    [CreateAssetMenu(menuName = "Male Side/Side Tuning")]
    public sealed class SideTuning : ScriptableObject
    {
        public const int StartHour = 9, EndHour = 16, FinalSide = 7;
        [Min(1)] public float secondsPerHour = 60;
        [Min(0)] public float hourlyIntervalIncrease = .11f;
        [Min(0)] public float sideIntervalIncrease = .12f;
        [Min(0)] public float hourlySpeedIncrease = .05f;
        [Min(1)] public float finalSideSpeedMultiplier = 2.2f;
        [Min(0)] public float hourlyRollBonus = .025f;
        [Min(0)] public float sideRollBonus = .035f;
        const float BreakerChanceStart = .05f, BreakerChanceCap = .30f;
        [Range(BreakerChanceStart, BreakerChanceCap)] public float maxBreakerDetourChance = BreakerChanceCap;
        [Min(1)] public float batteryCapacity = 116;
        [Min(0)] public float standbyDrain = .10f;
        [Min(0)] public float cctvExtraDrain = .26f;
        [Min(0)] public float flashlightExtraDrain = .12f;
        [Min(0)] public float shockCost = 2;

        static float SideProgress(int side) => Mathf.InverseLerp(1, FinalSide, side);

        public float FirstDelay(float basis, int side) => Interval(basis, StartHour, side);

        public float BreakerDetourChance(int side)
        {
            float maximum = Mathf.Clamp(maxBreakerDetourChance, BreakerChanceStart, BreakerChanceCap);
            return BreakerChanceStart * Mathf.Pow(maximum / BreakerChanceStart, SideProgress(side));
        }

        public float Interval(float basis, int hour, int side) =>
            basis / ((1 + (hour - StartHour) * hourlyIntervalIncrease) * (1 + (side - 1) * sideIntervalIncrease));

        public float Speed(float basis, int hour, int side) =>
            basis * Mathf.Pow(finalSideSpeedMultiplier, SideProgress(side)) * (1 + (hour - StartHour) * hourlySpeedIncrease);

        public float MovementThreshold(float threshold, int hour, int side) =>
            Mathf.Clamp01(threshold - (hour - StartHour) * hourlyRollBonus - (side - 1) * sideRollBonus);
    }
}
