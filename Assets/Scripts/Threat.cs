using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public abstract class Threat : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("shift"), SerializeField] protected SideDirector sideDirector;
        [SerializeField] protected AudioManager audioManager;
        [SerializeField] Animator animator;
        [System.Serializable]
        sealed class JumpscareAnimation
        {
            [Tooltip("Animator state path, e.g. Base Layer.Jumpscare")]
            public string state;
            [Min(.05f)] public float triggerDistance = 1.5f;
            [Min(.1f)] public float duration = 2;
        }

        [Header("Jumpscare")]
        [SerializeField] Transform jumpscareFocus;
        [SerializeField] JumpscareAnimation[] jumpscareAnimations;
        JumpscareAnimation selectedJumpscare;
        bool approachingPlayer;
        int movementStateHash;
        [SerializeField, Min(.1f)] protected float baseInterval = 7;
        [SerializeField, Min(.1f)] protected float baseSpeed = 1.4f;
        [SerializeField, Range(0, 1)] float moveThreshold = .28f;
        [SerializeField] protected bool showDebug;
        [ShowNonSerializedField] float lastRoll, effectiveInterval, effectiveSpeed, checkIn;
        protected float FirstDelay(float basis) => sideDirector.Tuning.FirstDelay(basis, sideDirector.Side);
        protected float NextCheck { get => checkIn; set => checkIn = value; }
        readonly Queue<Vector3> path = new();
        GhostNavigation navigation;
        bool commanded;
        protected GhostNavigation Navigation => navigation ? navigation : navigation = GetComponent<GhostNavigation>();
        static readonly int Motion = Animator.StringToHash("Motion");
        public abstract void ResetThreat();
        public string DisplayName => name.Split('·')[^1].Split(" - ")[0].Trim().Replace('_', ' ');
        public abstract void Tick(float delta);
        protected bool ApproachingPlayer => approachingPlayer;
        public bool JumpscareFinished
        {
            get
            {
                if (!animator || selectedJumpscare == null) return true;
                var state = animator.GetCurrentAnimatorStateInfo(0);
                return state.fullPathHash == Animator.StringToHash(selectedJumpscare.state) && state.normalizedTime >= 1f;
            }
        }
        public Vector3 JumpscareFocus
        {
            get
            {
                if (jumpscareFocus) return jumpscareFocus.position;
                var head = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
                return head ? head.position : transform.position + Vector3.up * 1.4f;
            }
        }
        protected void PlayAnimationState(string state)
        {
            if (!animator) return;
            int hash = Animator.StringToHash("Base Layer." + state);
            if (animator.HasState(0, hash)) animator.Play(hash, 0, 0);
        }
        protected bool Moving => path.Count > 0 || (Navigation && Navigation.Moving);
        protected bool MovementFailed => Navigation && Navigation.PathFailed;
        protected virtual void OnMovementStarted() { }

        // Returns false for unreachable positions; never falls back to walking through walls.
        public bool MoveTo(Vector3 position)
        {
            if (!Navigation || !Navigation.TryMoveTo(position)) return false;
            commanded = true;
            OnMovementStarted();
            return true;
        }

        public void Simulate(float delta)
        {
            if (!commanded) { Tick(delta); return; }
            // Hold at the commanded position until the next reset/side restart.
            Advance(delta);
        }

        protected bool ShouldAct(float delta)
        {
            NextCheck -= delta;
            if (NextCheck > 0) return false;
            effectiveInterval = sideDirector.Tuning.Interval(baseInterval, sideDirector.Hour, sideDirector.Side);
            NextCheck = effectiveInterval;
            lastRoll = Random.value;
            var pass = lastRoll > sideDirector.Tuning.MovementThreshold(moveThreshold, sideDirector.Hour, sideDirector.Side);
            SideLog.Info(this, showDebug, nameof(ShouldAct), $"{lastRoll:F2} / {pass} / {effectiveInterval:F1}s");
            return pass;
        }

        public void SetAnimationPaused(bool paused)
        {
            if (animator) animator.speed = paused ? 0 : 1;
            if (Navigation) Navigation.SetPaused(paused);
        }

#if UNITY_EDITOR
        UnityEngine.AI.NavMeshAgent debugAgent;
        internal void DebugAttack(Vector3 position)
        {
            StopMovement();
            approachingPlayer = false;
            // The player's desk is outside the walkable area.
            if (TryGetComponent(out debugAgent)) debugAgent.updatePosition = false;
            transform.position = position;
            AttackPlayer(0, DisplayName);
        }
#endif

        protected void ResetPosition(Vector3 position)
        {
#if UNITY_EDITOR
            if (debugAgent)
            {
                debugAgent.updatePosition = true;
                debugAgent = null;
            }
#endif
            path.Clear();
            commanded = false;
            approachingPlayer = false;
            selectedJumpscare = null;
            if (animator && movementStateHash != 0)
            {
                animator.Play(movementStateHash, 0, 0);
                movementStateHash = 0;
            }
            if (Navigation) Navigation.ResetPosition(position);
            else transform.position = position;
            if (animator) animator.SetFloat(Motion, 0);
        }

        // Called only after the enemy has reached the room.
        protected void AttackPlayer(float delta, string reason)
        {
            if (!approachingPlayer)
            {
                var valid = new List<JumpscareAnimation>();
                if (animator && jumpscareAnimations != null)
                    foreach (var entry in jumpscareAnimations)
                        if (entry != null && !string.IsNullOrWhiteSpace(entry.state) &&
                            animator.HasState(0, Animator.StringToHash(entry.state)))
                            valid.Add(entry);

                if (valid.Count == 0) { sideDirector.Lose(this, reason); return; }
                selectedJumpscare = valid[Random.Range(0, valid.Count)];
                approachingPlayer = true;
            }

            var player = sideDirector.PlayerPosition;
            var floorTarget = new Vector3(player.x, transform.position.y, player.z);
            if (Vector3.Distance(transform.position, floorTarget) <= selectedJumpscare.triggerDistance ||
                (!Moving && !PlanMovement(floorTarget)))
            {
                StopMovement();
                sideDirector.BeginJumpscare(this, selectedJumpscare.duration, reason);
                return;
            }

            Advance(delta);
        }

        internal void PlayJumpscare()
        {
            var direction = Vector3.ProjectOnPlane(sideDirector.PlayerPosition - transform.position, Vector3.up);
            if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction);
            movementStateHash = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
            animator.Play(Animator.StringToHash(selectedJumpscare.state), 0, 0);
        }

        protected void StopMovement()
        {
            path.Clear();
            commanded = false;
            if (Navigation) Navigation.Stop();
            if (animator) animator.SetFloat(Motion, 0);
        }

        protected void Go(Vector3 destination, Transform[] corners = null)
        {
            if (PlanMovement(destination, corners)) OnMovementStarted();
        }

        // Planning is silent so pursuit can change state before playing its start cue.
        protected bool PlanMovement(Vector3 destination, Transform[] corners = null, bool reverse = false)
        {
            if (Navigation) return Navigation.SetRoute(destination, corners, reverse);
            FollowWaypoints(destination, corners, reverse);
            return true;
        }

        protected void FollowWaypoints(Vector3 destination, Transform[] corners = null, bool reverse = false)
        {
            path.Clear();
            if (corners != null)
            {
                if (reverse)
                {
                    for (int i = corners.Length - 1; i >= 0; i--)
                        if (corners[i]) path.Enqueue(corners[i].position);
                }
                else foreach (var corner in corners) if (corner) path.Enqueue(corner.position);
            }
            path.Enqueue(destination);
        }

        protected bool Advance(float delta, float motion = .5f, float speedMultiplier = 1)
        {
            effectiveSpeed = sideDirector.Tuning.Speed(baseSpeed, sideDirector.Hour, sideDirector.Side) * speedMultiplier;
            if (path.Count == 0 && Navigation)
            {
                bool arrived = Navigation.Advance(effectiveSpeed);
                if (animator) animator.SetFloat(Motion, Navigation.Moving ? motion : 0);
                return arrived;
            }
            var remaining = effectiveSpeed * delta;
            while (path.Count > 0)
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
