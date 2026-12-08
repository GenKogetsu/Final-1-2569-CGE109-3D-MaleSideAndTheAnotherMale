using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public abstract class Threat : MonoBehaviour
    {
        [SerializeField] protected ShiftDirector shift;
        [SerializeField] protected AudioManager audioManager;
        [SerializeField] Animator animator;
        [SerializeField, Min(.1f)] protected float baseInterval = 7;
        [SerializeField, Min(.1f)] protected float baseSpeed = 1.4f;
        [SerializeField, Range(0, 1)] float moveThreshold = .28f;
        [SerializeField] protected bool showDebug;
        [ShowNonSerializedField] float lastRoll, effectiveInterval, effectiveSpeed, checkIn;
        protected float NextCheck { get => checkIn; set => checkIn = value; }
        readonly Queue<Vector3> path = new();
        GhostNavigation navigation;
        bool commanded;
        GhostNavigation Navigation => navigation ? navigation : navigation = GetComponent<GhostNavigation>();
        static readonly int Motion = Animator.StringToHash("Motion");
        public abstract void ResetThreat();
        public abstract void Tick(float delta);
        protected bool Moving => Navigation ? Navigation.Moving : path.Count > 0;

        // Returns false for unreachable positions; never falls back to walking through walls.
        public bool MoveTo(Vector3 position)
        {
            if (!Navigation || !Navigation.TryMoveTo(position)) return false;
            commanded = true;
            return true;
        }

        public void Simulate(float delta)
        {
            if (!commanded) { Tick(delta); return; }
            // Hold at the commanded position until the next reset/shift restart.
            Advance(delta);
        }

        protected bool ShouldAct(float delta)
        {
            NextCheck -= delta;
            if (NextCheck > 0) return false;
            effectiveInterval = shift.Tuning.Interval(baseInterval, shift.Hour, shift.Side);
            NextCheck = effectiveInterval;
            lastRoll = Random.value;
            var pass = lastRoll > shift.Tuning.MovementThreshold(moveThreshold, shift.Hour, shift.Side);
            ShiftLog.Info(this, showDebug, nameof(ShouldAct), $"{lastRoll:F2} / {pass} / {effectiveInterval:F1}s");
            return pass;
        }

        public void SetAnimationPaused(bool paused)
        {
            if (animator) animator.speed = paused ? 0 : 1;
            if (Navigation) Navigation.SetPaused(paused);
        }

        protected void ResetPosition(Vector3 position)
        {
            path.Clear();
            commanded = false;
            if (Navigation) Navigation.ResetPosition(position);
            else transform.position = position;
            if (animator) animator.SetFloat(Motion, 0);
        }

        protected void Go(Vector3 destination, Transform[] corners = null)
        {
            if (Navigation) { Navigation.SetRoute(destination, corners); return; }
            path.Clear();
            if (corners != null)
                foreach (var corner in corners)
                    if (corner) path.Enqueue(corner.position);
            path.Enqueue(destination);
        }

        protected void GoBack(Vector3 destination, Transform[] corners)
        {
            if (Navigation) { Navigation.SetRoute(destination, corners, true); return; }
            path.Clear();
            if (corners != null)
                for (int i = corners.Length - 1; i >= 0; i--)
                    if (corners[i]) path.Enqueue(corners[i].position);
            path.Enqueue(destination);
        }

        protected bool Advance(float delta, float motion = .5f, float speedMultiplier = 1)
        {
            effectiveSpeed = shift.Tuning.Speed(baseSpeed, shift.Hour, shift.Side) * speedMultiplier;
            if (Navigation)
            {
                bool arrived = Navigation.Advance(effectiveSpeed);
                if (animator) animator.SetFloat(Motion, Navigation.Moving ? motion : 0);
                return arrived;
            }
            var remaining = effectiveSpeed * delta;
            while (Moving)
            {
                var target = path.Peek();
                var displacement = target - transform.position;
                var flat = Vector3.ProjectOnPlane(displacement, Vector3.up);
                if (flat.sqrMagnitude > .001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 520 * delta);
                if (displacement.magnitude > remaining)
                {
                    transform.position = Vector3.MoveTowards(transform.position, target, remaining);
                    if (animator) animator.SetFloat(Motion, motion);
                    return false;
                }
                remaining -= displacement.magnitude;
                transform.position = path.Dequeue();
            }

            if (animator) animator.SetFloat(Motion, 0);
            return true;
        }
    }
}
