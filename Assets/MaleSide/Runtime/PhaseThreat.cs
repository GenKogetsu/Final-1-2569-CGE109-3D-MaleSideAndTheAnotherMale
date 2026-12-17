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
        [SerializeField, Min(1)] float pursuitStallTimeout = 5;
        [ShowNonSerializedField] int phase;
        Vector3 pursuitProgress;
        float pursuitStallTime;
        int pursuitRetries;
        public int Phase => phase;
        public SecurityCamera ShockCamera => shockCamera;
        public string LocationName => shockCamera ? shockCamera.RoomName : "CAM 09";

        protected override void OnMovementStarted()
        {
            if (phase == 4) audioManager.PlayPursuit(rush);
            else audioManager.Play(buildup);
        }

        public override void ResetThreat()
        {
            phase = 0;
            pursuitRetries = 0;
            pursuitStallTime = 0;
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
                if (Advance(delta, 1, 2.65f))
                {
                    shift.Lose($"The {LocationName} intruder reached you.");
                    return;
                }
                if ((transform.position - pursuitProgress).sqrMagnitude >= .01f)
                {
                    pursuitProgress = transform.position;
                    pursuitStallTime = 0;
                }
                else pursuitStallTime += delta;
                if (MovementFailed || pursuitStallTime >= pursuitStallTimeout) RecoverPursuit();
                return;
            }
            if (Moving) { Advance(delta); return; }
            if (!ShouldAct(delta)) return;
            phase++;
            if (phase == 4)
            {
                if (!PlanMovement(target.position, rushCorners))
                {
                    CancelPursuit();
                    return;
                }
                pursuitRetries = 0;
                pursuitProgress = transform.position;
                pursuitStallTime = 0;
                shift.BeginPursuit();
                OnMovementStarted();
            }
            else
            {
                Go(phaseStops[phase].position);
            }
            ShiftLog.Info(this, showDebug, nameof(Tick), $"Phase {phase}");
        }

        void RecoverPursuit()
        {
            if (pursuitRetries < 2)
            {
                pursuitRetries++;
                if (PlanMovement(target.position, rushCorners))
                {
                    pursuitProgress = transform.position;
                    pursuitStallTime = 0;
                    return;
                }
            }
            CancelPursuit();
        }

        void CancelPursuit()
        {
            // Keep the current position; retry later without killing the player or warping through walls.
            StopMovement();
            phase = 3;
            NextCheck = Mathf.Max(1, firstDelay);
            shift.EndPursuit();
        }
    }
}
