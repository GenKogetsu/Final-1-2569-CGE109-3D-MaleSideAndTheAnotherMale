using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public sealed class FrontThreat : Threat
    {
        enum Step { Waiting, Traveling, CheckingDoor, Entering, Retreating }

        [SerializeField] RouteNode origin;
        [SerializeField] Transform officeEntry;
        [SerializeField] OfficeControls office;
        [SerializeField] AudioSource warning, steps;
        [SerializeField, Min(1)] float arrivalGrace = 3.7f;
        [SerializeField, Min(0)] float firstDelay = 9;
        [ShowNonSerializedField] Step step;
        [ShowNonSerializedField] RouteNode current;
        RouteNode destination;
        Vector3 previousStop, travelTarget;
        RouteNode previousNode;
        Transform[] previousCorners;
        float grace, retryDelay;
        bool canDetour;

        protected override void OnMovementStarted() => audioManager.Play(steps);

        public override void ResetThreat()
        {
            current = origin;
            previousNode = null;
            retryDelay = 0;
            canDetour = false;
            ResetPosition(origin.PickStop());
            NextCheck = firstDelay;
            step = Step.Waiting;
        }

        public override void Tick(float delta)
        {
            if (MovementFailed && !ApproachingPlayer &&
                step is Step.Traveling or Step.Entering or Step.Retreating)
            {
                retryDelay -= delta;
                if (retryDelay > 0) return;
                // Keep the selected route and stop, even when a node has several possible stops.
                if (step == Step.Traveling) Go(travelTarget, previousCorners);
                else if (step == Step.Entering) Go(officeEntry.position);
                else GoBack(previousStop, previousCorners);
                retryDelay = MovementFailed ? 1f : 0;
                return;
            }
            switch (step)
            {
                case Step.Waiting:
                    if (!ShouldAct(delta)) break;
                    if (canDetour)
                    {
                        canDetour = false;
                        var breaker = sideDirector.PickBreakerDetour();
                        if (breaker && Travel(breaker, null, optional: true)) break;
                    }
                    var link = current.PickLink();
                    if (link == null)
                    {
                        audioManager.Play(warning);
                        grace = arrivalGrace;
                        step = Step.CheckingDoor;
                        break;
                    }
                    Travel(link.destination, link.corners);
                    break;
                case Step.Traveling:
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
                        if (!previousNode)
                        {
                            previousStop = current.transform.position - transform.forward * 1.3f;
                            previousCorners = null;
                        }
                        GoBack(previousStop, previousCorners);
                        step = Step.Retreating;
                    }
                    else
                    {
                        Go(officeEntry.position);
                        step = Step.Entering;
                    }
                    break;
                case Step.Entering:
                    if (ApproachingPlayer || Advance(delta)) AttackPlayer(delta, $"{DisplayName} reached the office.");
                    break;
                case Step.Retreating:
                    if (!Advance(delta)) break;
                    if (previousNode) current = previousNode;
                    else { ResetThreat(); break; }
                    canDetour = true;
                    NextCheck = firstDelay;
                    step = Step.Waiting;
                    break;
            }
        }

        bool Travel(RouteNode next, Transform[] corners, bool optional = false)
        {
            var stop = next.PickStop();
            if (PlanMovement(stop, corners)) OnMovementStarted();
            else if (optional) return false;
            previousNode = current;
            previousStop = transform.position;
            previousCorners = corners;
            destination = next;
            travelTarget = stop;
            step = Step.Traveling;
            return true;
        }
    }
}
