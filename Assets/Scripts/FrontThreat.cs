using System.Collections.Generic;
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
        Vector3 travelTarget;
        Transform[] travelCorners;
        RouteNode[] nodes;
        readonly List<RouteNode> candidates = new();
        float grace, retryDelay;
        bool canDetour, sabotaging, playingWarning;

        void Awake() => nodes = FindObjectsByType<RouteNode>();

        protected override void OnMovementStarted() => audioManager.Play(steps);

        public override void ResetThreat()
        {
            current = origin;
            retryDelay = 0;
            canDetour = sabotaging = false;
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
                if (step == Step.Traveling) Go(travelTarget, travelCorners);
                else if (step == Step.Entering) Go(officeEntry.position);
                else if (!PlanMovement(travelTarget)) Retreat();
                else OnMovementStarted();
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
                        if (breaker && Travel(breaker, null, optional: true))
                        {
                            sabotaging = true;
                            break;
                        }
                    }
                    var link = current.PickLink();
                    if (link == null)
                    {
                        CheckDoor();
                        break;
                    }
                    Travel(link.destination, link.corners);
                    break;
                case Step.Traveling:
                    if (!Advance(delta)) break;
                    current = destination;
                    if (sabotaging) sideDirector.CompleteBreakerDetour(current);
                    sabotaging = false;
                    if (!current.HasOutgoing) CheckDoor();
                    else step = Step.Waiting;
                    break;
                case Step.CheckingDoor:
                    if (playingWarning ? warning && warning.isPlaying : (grace -= delta) > 0) break;
                    if (office.Hidden) Retreat();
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
                    current = destination;
                    canDetour = true;
                    NextCheck = firstDelay;
                    step = Step.Waiting;
                    break;
            }
        }

        void CheckDoor()
        {
            audioManager.Play(warning);
            playingWarning = warning && warning.isPlaying;
            grace = warning && warning.clip && Mathf.Abs(warning.pitch) > .01f
                ? warning.clip.length / Mathf.Abs(warning.pitch) : arrivalGrace;
            step = Step.CheckingDoor;
        }

        void Retreat()
        {
            // Use the authored stops in the camera frames. The office threshold is a terminal node.
            candidates.Clear();
            foreach (var node in nodes)
                if (node && node.isActiveAndEnabled && node.HasOutgoing && node.gameObject.scene == gameObject.scene)
                    candidates.Add(node);

            var player = sideDirector.PlayerPosition;
            while (candidates.Count > 0)
            {
                float total = 0;
                foreach (var node in candidates) total += Vector3.Distance(player, node.transform.position);
                float roll = Random.value * total;
                int index = 0;
                for (; index < candidates.Count - 1; index++)
                {
                    roll -= Vector3.Distance(player, candidates[index].transform.position);
                    if (roll <= 0) break;
                }
                var target = candidates[index];
                candidates.RemoveAt(index);
                if (!Travel(target, null, optional: true)) continue;
                step = Step.Retreating;
                return;
            }
            Travel(origin, null);
        }

        bool Travel(RouteNode next, Transform[] corners, bool optional = false)
        {
            var stop = next.PickStop();
            if (PlanMovement(stop, corners)) OnMovementStarted();
            else if (optional) return false;
            travelCorners = corners;
            destination = next;
            travelTarget = stop;
            step = Step.Traveling;
            return true;
        }
    }
}
