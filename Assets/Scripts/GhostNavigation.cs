using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MaleSide
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GhostNavigation : MonoBehaviour
    {
        [SerializeField, Min(.05f)] float sampleDistance = .6f;
        [SerializeField] bool traverseDuctLinks;
        readonly Queue<NavMeshPath> legs = new();
        readonly Queue<Vector3> ductPoints = new();
        NavMeshAgent agent;
        Vector3 legTarget;
        bool traveling, paused;
        bool traversingDuct, previousUpdatePosition;
        public bool Moving => traveling;
        public bool PathFailed { get; private set; }
        NavMeshAgent Agent => agent ? agent : agent = GetComponent<NavMeshAgent>();
        NavMeshQueryFilter Filter => new() { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };

        void Awake()
        {
            if (traverseDuctLinks) Agent.autoTraverseOffMeshLink = false;
        }

        public bool TryMoveTo(Vector3 position) => SetRoute(position, null);

        // The baked duct mesh connects some ceiling segments only via the rooms below.
        // Keep the agent stationary while the transform follows the authored duct centerline.
        public void BeginDuctCrawl()
        {
            Stop();
            Agent.updatePosition = false;
        }

        public void Stop()
        {
            FinishDuctTraversal();
            legs.Clear();
            traveling = false;
            if (Agent.isOnNavMesh) { Agent.ResetPath(); Agent.isStopped = true; }
        }

        public bool SetRoute(Vector3 destination, Transform[] corners, bool reverse = false)
        {
            FinishDuctTraversal();
            var planned = new Queue<NavMeshPath>();
            var points = new List<Vector3>();
            if (corners != null)
            {
                if (reverse)
                {
                    for (int i = corners.Length - 1; i >= 0; i--)
                        if (corners[i]) points.Add(corners[i].position);
                }
                else foreach (var corner in corners) if (corner) points.Add(corner.position);
            }
            points.Add(destination);
            if (!Agent.isOnNavMesh) return Fail();
            var from = Agent.nextPosition;
            foreach (var point in points)
            {
                if (!NavMesh.SamplePosition(point, out var hit, sampleDistance, Filter) ||
                    Mathf.Abs(hit.position.y - point.y) > sampleDistance) return Fail();
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(from, hit.position, Filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete) return Fail();
                planned.Enqueue(path);
                from = hit.position;
            }
            legs.Clear();
            foreach (var path in planned) legs.Enqueue(path);
            PathFailed = false;
            traveling = true;
            Agent.isStopped = paused;
            return StartLeg();
        }

        bool StartLeg()
        {
            if (legs.Count == 0) { traveling = false; Agent.isStopped = true; return true; }
            var path = legs.Dequeue();
            if (path.corners.Length == 0) return Fail();
            legTarget = path.corners[path.corners.Length - 1];
            if (!Agent.SetPath(path)) return Fail();
            return true;
        }

        bool Fail()
        {
            FinishDuctTraversal();
            PathFailed = true;
            traveling = false;
            legs.Clear();
            if (Agent.isOnNavMesh) { Agent.ResetPath(); Agent.isStopped = true; }
            return false;
        }

        public bool Advance(float speed)
        {
            if (PathFailed) return false;
            if (!traveling) return true;
            if (!Agent.isOnNavMesh) { Fail(); return false; }
            Agent.speed = speed;
            Agent.isStopped = paused;
            if (paused || Agent.pathPending) return false;
            if (Agent.isOnOffMeshLink)
            {
                if (traverseDuctLinks) AdvanceDuct(speed);
                return false;
            }
            if (Agent.pathStatus != NavMeshPathStatus.PathComplete) { Fail(); return false; }
            float tolerance = Agent.stoppingDistance + .04f;
            // Some engine versions discard the completed path before remainingDistance is refreshed.
            if (Agent.remainingDistance > tolerance &&
                Vector3.Distance(Agent.nextPosition, legTarget) > tolerance) return false;
            if (!StartLeg()) return false;
            return !traveling;
        }

        public void SetPaused(bool value)
        {
            paused = value;
            if (Agent.isOnNavMesh)
            {
                Agent.isStopped = value || !traveling;
                if (value) Agent.velocity = Vector3.zero;
            }
        }

        public bool ResetPosition(Vector3 position)
        {
            FinishDuctTraversal();
            legs.Clear(); traveling = false; PathFailed = false;
            if (!NavMesh.SamplePosition(position, out var hit, sampleDistance, Filter)) return Fail();
            if (!Agent.Warp(hit.position)) return Fail();
            if (traverseDuctLinks) Agent.updatePosition = true;
            Agent.ResetPath(); Agent.isStopped = true;
            return true;
        }

        void AdvanceDuct(float speed)
        {
            if (!traversingDuct)
            {
                var link = Agent.currentOffMeshLinkData;
                var start = link.startPos + Vector3.up * Agent.baseOffset;
                var end = link.endPos + Vector3.up * Agent.baseOffset;
                previousUpdatePosition = Agent.updatePosition;
                Agent.updatePosition = false;
                traversingDuct = true;
                // Crawl above the ceiling first, then descend vertically at the outlet.
                // On retreat, climb the same shaft before returning along the upper duct.
                if (end.y < start.y)
                    ductPoints.Enqueue(new Vector3(end.x, start.y, end.z));
                else
                    ductPoints.Enqueue(new Vector3(start.x, end.y, start.z));
                ductPoints.Enqueue(end);
            }

            var target = ductPoints.Peek();
            var displacement = target - transform.position;
            var horizontal = Vector3.ProjectOnPlane(displacement, Vector3.up);
            if (horizontal.sqrMagnitude > .001f)
                transform.rotation = Quaternion.LookRotation(horizontal);
            float travelSpeed = displacement.y < -.01f && horizontal.sqrMagnitude < .01f
                ? Mathf.Max(speed, 4) : speed;
            transform.position = Vector3.MoveTowards(transform.position, target, travelSpeed * Time.deltaTime);
            if (Vector3.Distance(transform.position, target) > .01f) return;
            ductPoints.Dequeue();
            if (ductPoints.Count == 0) FinishDuctTraversal();
        }

        void FinishDuctTraversal()
        {
            if (!traversingDuct) return;
            if (Agent.isOnOffMeshLink) Agent.CompleteOffMeshLink();
            Agent.updatePosition = previousUpdatePosition;
            ductPoints.Clear();
            traversingDuct = false;
        }
    }
}
