using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public sealed class VentThreat : Threat
    {
        enum Step { Waiting, Crawling, AtGate, Retreating, Entering }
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
                    if (!PlanMovement(route == 0 ? gateA.position : gateB.position, route == 0 ? ductA : ductB)) { ResetThreat(); break; }
                    audioManager.Play(RouteCue);
                    step = Step.Crawling;
                    break;
                case Step.Crawling:
                    if (MovementFailed) { ResetThreat(); break; }
                    if (!Advance(delta, .5f)) break;
                    audioManager.Play(RouteCue);
                    grace = reactionWindow;
                    step = Step.AtGate;
                    break;
                case Step.AtGate:
                    grace -= delta;
                    if (vents.LockedRoute == route)
                    {
                        if (!PlanMovement(origin.position, route == 0 ? ductA : ductB, true)) { ResetThreat(); break; }
                        step = Step.Retreating;
                        break;
                    }
                    if (grace > 0) break;
                    if (!PlanMovement(officeEntry.position, route == 0 ? exitA : exitB)) { ResetThreat(); break; }
                    audioManager.Play(RouteCue);
                    step = Step.Entering;
                    break;
                case Step.Retreating:
                    if (MovementFailed || Advance(delta, .5f)) ResetThreat();
                    break;
                case Step.Entering:
                    if (!ApproachingPlayer && MovementFailed) { ResetThreat(); break; }
                    if (ApproachingPlayer || Advance(delta, .5f))
                        AttackPlayer(delta, route == 0 ? $"{DisplayName} entered through the front duct." : $"{DisplayName} entered through the recording room side duct.");
                    break;
            }
        }
    }
}
