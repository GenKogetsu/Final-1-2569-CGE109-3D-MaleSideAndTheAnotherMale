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
        bool returning;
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
            returning = false;
            pursuitRetries = 0;
            pursuitStallTime = 0;
            ResetPosition(phaseStops[0].position);
            NextCheck = FirstDelay(firstDelay);
            PlayAnimationState("Idle Phase 0");
        }

        public bool TryShock()
        {
            if (!sideDirector.Working || phase is < 1 or > 3 || !sideDirector.SpendShock()) return false;
            audioManager.Play(shock);
            returning = true;
            phase = 0;
            PlanMovement(phaseStops[0].position);
            PlayAnimationState("Return Walk");
            SideLog.Info(this, showDebug, nameof(TryShock), "Walking back to phase zero");
            return true;
        }

        public override void Tick(float delta)
        {
            if (returning)
            {
                if (MovementFailed)
                {
                    PlanMovement(phaseStops[0].position);
                    return;
                }
                if (!Advance(delta)) return;
                returning = false;
                NextCheck = FirstDelay(firstDelay);
                PlayAnimationState("Idle Phase 0");
                return;
            }
            if (phase == 4)
            {
                if (ApproachingPlayer || Advance(delta, 1, 2.65f))
                {
                    AttackPlayer(delta, $"{DisplayName} reached you from {LocationName}.");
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
            if (Moving)
            {
                if (Advance(delta)) PlayAnimationState($"Idle Phase {phase}");
                return;
            }
            if (MovementFailed)
            {
                if (PlanMovement(phaseStops[phase].position)) PlayAnimationState($"Walk to Phase {phase}");
                return;
            }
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
                PlayAnimationState("Phase 4 Run");
                OnMovementStarted();
            }
            else
            {
                if (PlanMovement(phaseStops[phase].position))
                {
                    PlayAnimationState($"Walk to Phase {phase}");
                    OnMovementStarted();
                }
            }
            SideLog.Info(this, showDebug, nameof(Tick), $"Phase {phase}");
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
            PlayAnimationState("Idle Phase 3");
            NextCheck = Mathf.Max(1, FirstDelay(firstDelay));
        }
    }
}
