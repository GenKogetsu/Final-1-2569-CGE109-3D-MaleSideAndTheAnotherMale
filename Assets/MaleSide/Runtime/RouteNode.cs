using System;
using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public sealed class RouteNode : MonoBehaviour
    {
        [Serializable]
        public sealed class Link
        {
            public RouteNode destination;
            [Range(0, 1)] public float weight = .20f;
            public Transform[] corners;
            [HideInInspector] public float appliedWeight = -1;

            public Link(RouteNode destination, float weight, Transform[] corners)
            {
                this.destination = destination;
                this.weight = weight;
                this.corners = corners;
            }
        }

        [SerializeField] Transform[] stops;
        [SerializeField] List<Link> links = new();
        [SerializeField, HideInInspector] int previousLinkCount;
        [SerializeField] bool showDebug;
        [ShowNonSerializedField] float weightTotal;

        public Vector3 PickStop() => stops.Length == 0 ? transform.position
            : stops[UnityEngine.Random.Range(0, stops.Length)].position;

        public bool HasOutgoing => links.Exists(link => link.destination && link.weight > 0);

        public Link PickLink()
        {
            var roll = UnityEngine.Random.value;
            Link last = null;
            float total = 0;
            foreach (var link in links)
                if (link.destination && link.weight > 0) total += link.weight;

            roll *= total;
            foreach (var link in links)
            {
                if (!link.destination || link.weight <= 0) continue;
                last = link;
                roll -= link.weight;
                if (roll < 0) break;
            }
            if (last != null) ShiftLog.Info(this, showDebug, nameof(PickLink), last.destination.name);
            return last;
        }

        void OnValidate()
        {
            if (links.Count == previousLinkCount + 1 && previousLinkCount > 0)
            {
                // The default Unity list UI duplicates the last row when its size grows.
                var added = links[links.Count - 1];
                if (!added.destination || added.destination == links[links.Count - 2].destination)
                {
                    added.destination = null;
                    added.corners = Array.Empty<Transform>();
                    added.weight = .20f;
                    added.appliedWeight = -1;
                }
            }
            previousLinkCount = links.Count;
            if (links.Count == 0) { weightTotal = 0; return; }
            int changed = -1, count = 0;
            float total = 0;
            for (int i = 0; i < links.Count; i++)
            {
                var link = links[i];
                link.weight = Mathf.Clamp01(link.weight);
                total += link.weight;
                if (Mathf.Approximately(link.appliedWeight, link.weight)) continue;
                changed = i;
                count++;
            }

            if (links.Count == 1) links[0].weight = 1;
            else if (count == 1)
            {
                var edit = links[changed];
                float sumOthers = total - edit.weight;
                float remaining = 1 - edit.weight;
                for (int i = 0; i < links.Count; i++)
                {
                    if (i == changed) continue;
                    links[i].weight = sumOthers > .00001f
                        ? links[i].weight * remaining / sumOthers : remaining / (links.Count - 1);
                }
            }
            else if (!Mathf.Approximately(total, 1))
            {
                foreach (var link in links) link.weight = total > .00001f ? link.weight / total : 1f / links.Count;
            }

            weightTotal = 0;
            foreach (var link in links)
            {
                link.appliedWeight = link.weight;
                weightTotal += link.weight;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.15f, .8f, .9f);
            foreach (var link in links)
            {
                if (!link.destination) continue;
                var previous = transform.position;
                if (link.corners != null)
                    foreach (var corner in link.corners)
                    {
                        if (!corner) continue;
                        Gizmos.DrawLine(previous, corner.position);
                        previous = corner.position;
                    }
                Gizmos.DrawLine(previous, link.destination.transform.position);
            }
        }
    }
}
