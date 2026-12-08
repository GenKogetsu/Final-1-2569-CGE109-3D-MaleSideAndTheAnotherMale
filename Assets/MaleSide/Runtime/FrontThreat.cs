using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public sealed class FrontThreat : Threat
    {
        enum Step { Waiting, Traveling, CheckingDoor, Entering, Retreating }

        [SerializeField] string intruderName = "An intruder";
        [SerializeField] RouteNode origin;
        [SerializeField] Transform officeEntry;
        [SerializeField] OfficeControls office;
        [SerializeField] AudioSource warning, steps;
        [SerializeField, Min(1)] float arrivalGrace = 3.7f;
        [SerializeField, Min(0)] float firstDelay = 9;
        [SerializeField, Min(.15f)] float footstepBeat = .54f;
        [ShowNonSerializedField] Step step;
        [ShowNonSerializedField] RouteNode current;
        RouteNode destination;
        Vector3 previousStop;
        RouteNode previousNode;
        Transform[] previousCorners;
        float grace, beatIn;

        public override void ResetThreat()
        {
            current = origin;
            previousNode = null;
            ResetPosition(origin.PickStop());
            NextCheck = firstDelay;
            step = Step.Waiting;
        }

        public override void Tick(float delta)
        {
            switch (step)
            {
                case Step.Waiting:
                    if (!ShouldAct(delta)) break;
                    var link = current.PickLink();
                    if (link == null)
                    {
                        audioManager.Play(warning);
                        grace = arrivalGrace;
                        step = Step.CheckingDoor;
                        break;
                    }
                    previousNode = current;
                    previousStop = transform.position;
                    previousCorners = link.corners;
                    destination = link.destination;
                    Go(destination.PickStop(), link.corners);
                    beatIn = 0;
                    step = Step.Traveling;
                    break;
                case Step.Traveling:
                    PlayFootstep(delta);
                    if (!Advance(delta)) break;
                    current = destination;
                    if (!current.HasOutgoing) NextCheck = 0;
                    step = Step.Waiting;
                    break;
                case Step.CheckingDoor:
                    grace -= delta;
                    if (grace > 0) break;
                    if (office.Hidden)
                    {
                        if (previousNode) GoBack(previousStop, previousCorners);
                        else Go(current.transform.position - transform.forward * 1.3f);
                        beatIn = 0;
                        step = Step.Retreating;
                    }
                    else
                    {
                        Go(officeEntry.position);
                        beatIn = 0;
                        step = Step.Entering;
                    }
                    break;
                case Step.Entering:
                    PlayFootstep(delta);
                    if (Advance(delta)) shift.Lose($"{intruderName} reached the office.");
                    break;
                case Step.Retreating:
                    PlayFootstep(delta);
                    if (!Advance(delta)) break;
                    if (previousNode) current = previousNode;
                    else { ResetThreat(); break; }
                    NextCheck = firstDelay;
                    step = Step.Waiting;
                    break;
            }
        }

        void PlayFootstep(float delta)
        {
            beatIn -= delta;
            if (beatIn > 0) return;
            audioManager.Play(steps);
            float speedRatio = shift.Tuning.Speed(1, shift.Hour, shift.Side);
            beatIn = footstepBeat / speedRatio;
        }
    }
}
