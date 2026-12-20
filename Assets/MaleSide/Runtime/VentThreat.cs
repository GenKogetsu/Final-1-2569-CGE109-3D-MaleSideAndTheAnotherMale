using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public sealed class VentThreat : Threat
    {
        enum Step { Waiting, Crawling, AtGate, Retreating, Descending, Entering }
        [SerializeField] Transform origin, gateA, gateB, officeEntry;
        [SerializeField] Transform[] ductA, ductB, exitA, exitB;
        [SerializeField] VentLocks vents;
        [SerializeField] AudioSource cueA, cueB;
        [SerializeField, Min(1)] float reactionWindow = 4;
        [SerializeField, Min(0)] float firstDelay = 27;
        [ShowNonSerializedField] Step step;
        [ShowNonSerializedField] int route = -1;
        float grace;

        AudioSource RouteCue => route == 0 ? cueA : cueB;
        Transform[] Duct => route == 0 ? ductA : ductB;
        Vector3 Outlet => route == 0 ? gateA.position : gateB.position;

        public override void ResetThreat()
        {
            route = -1;
            ResetPosition(origin.position);
            step = Step.Waiting;
            NextCheck = firstDelay;
        }

        public override void Tick(float delta)
        {
            switch (step)
            {
                case Step.Waiting:
                    if (!ShouldAct(delta)) break;
                    route = Random.Range(0, 2);
                    if (Navigation) Navigation.BeginDuctCrawl();
                    // Gate markers are on the room floor. Wait directly above the chosen shaft.
                    var top = Outlet;
                    top.y = Duct.Length > 0 ? Duct[^1].position.y : origin.position.y;
                    FollowWaypoints(top, Duct);
                    audioManager.Play(RouteCue);
                    step = Step.Crawling;
                    break;
                case Step.Crawling:
                    if (!Advance(delta, .5f)) break;
                    audioManager.Play(RouteCue);
                    grace = reactionWindow;
                    step = Step.AtGate;
                    break;
                case Step.AtGate:
                    grace -= delta;
                    if (vents.LockedRoute == route)
                    {
                        FollowWaypoints(origin.position, Duct, true);
                        step = Step.Retreating;
                        break;
                    }
                    if (grace > 0) break;
                    FollowWaypoints(Outlet);
                    audioManager.Play(RouteCue);
                    step = Step.Descending;
                    break;
                case Step.Retreating:
                    if (Advance(delta, .5f)) ResetThreat();
                    break;
                case Step.Descending:
                    if (!Advance(delta, .5f, 3)) break;
                    if (Navigation) Navigation.ResetPosition(Outlet);
                    Go(officeEntry.position, route == 0 ? exitA : exitB);
                    step = Step.Entering;
                    break;
                case Step.Entering:
                    if (ApproachingPlayer || MovementFailed || Advance(delta, .5f))
                        AttackPlayer(delta, route == 0 ? $"{DisplayName} entered through the front duct." : $"{DisplayName} entered through the recording room side duct.");
                    break;
            }
        }
    }
}
