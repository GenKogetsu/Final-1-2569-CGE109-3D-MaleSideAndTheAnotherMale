using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public sealed class PhaseThreat : Threat
    {
        [SerializeField] Transform[] phaseStops;
        [SerializeField] Transform[] rushCorners;
        [SerializeField] Transform target;
        [SerializeField] SecurityCamera shockCamera;
        [SerializeField] AudioSource buildup, rush, shock;
        [SerializeField, Min(0)] float firstDelay = 23;
        [ShowNonSerializedField] int phase;
        public int Phase => phase;
        public SecurityCamera ShockCamera => shockCamera;
        public string LocationName => shockCamera ? shockCamera.RoomName : "CAM 09";

        public override void ResetThreat()
        {
            phase = 0;
            ResetPosition(phaseStops[0].position);
            NextCheck = firstDelay;
        }

        public bool TryShock()
        {
            if (!shift.Working || phase is < 1 or > 3 || !shift.SpendShock()) return false;
            audioManager.Play(shock);
            ResetThreat();
            ShiftLog.Info(this, showDebug, nameof(TryShock), "Returned to phase zero");
            return true;
        }

        public override void Tick(float delta)
        {
            if (phase == 4)
            {
                if (Advance(delta, 1, 2.65f)) shift.Lose($"The {LocationName} intruder reached you.");
                return;
            }
            if (Moving) { Advance(delta); return; }
            if (!ShouldAct(delta)) return;
            phase++;
            if (phase == 4)
            {
                shift.BeginPursuit();
                audioManager.Play(rush);
                Go(target.position, rushCorners);
            }
            else
            {
                audioManager.Play(buildup);
                Go(phaseStops[phase].position);
            }
            ShiftLog.Info(this, showDebug, nameof(Tick), $"Phase {phase}");
        }
    }
}
