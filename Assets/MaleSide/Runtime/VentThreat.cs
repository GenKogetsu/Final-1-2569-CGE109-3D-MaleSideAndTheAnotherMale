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
                    Go(route == 0 ? gateA.position : gateB.position, route == 0 ? ductA : ductB);
                    audioManager.Play(route == 0 ? cueA : cueB);
                    step = Step.Crawling;
                    break;
                case Step.Crawling:
                    if (!Advance(delta, .5f)) break;
                    grace = reactionWindow;
                    audioManager.Play(route == 0 ? cueA : cueB);
                    step = Step.AtGate;
                    break;
                case Step.AtGate:
                    grace -= delta;
                    if (vents.LockedRoute == route)
                    {
                        GoBack(origin.position, route == 0 ? ductA : ductB);
                        step = Step.Retreating;
                        break;
                    }
                    if (grace > 0) break;
                    Go(officeEntry.position, route == 0 ? exitA : exitB);
                    step = Step.Entering;
                    break;
                case Step.Retreating:
                    if (Advance(delta, .5f)) ResetThreat();
                    break;
                case Step.Entering:
                    if (Advance(delta, .5f)) shift.Lose("The crawler entered through the side door.");
                    break;
            }
        }
    }
}
