using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public sealed class SecurityCamera : MonoBehaviour
    {
        [SerializeField] int number, floor;
        [SerializeField] string roomName;
        [SerializeField] Camera feed;
        [SerializeField] Light nightVision;
        [SerializeField, Range(0, 20)] float sweep = 5;
        [SerializeField, Min(1)] float sweepSeconds = 10;
        [SerializeField, Min(1)] float gizmoRange = 8;
        [SerializeField] bool showDebug;
        [ShowNonSerializedField] float sweepAngle;
        float time, nightVisionIntensity, lowLightBlend;
        Quaternion restRotation, restModelRotation;

        public int Number => number;
        public int Floor => floor;
        public string RoomName => string.IsNullOrEmpty(roomName) ? name : roomName;

        void Awake()
        {
            // Imported CCTV models may use mirrored scale. Capture the authored world view.
            restRotation = feed.transform.rotation;
            restModelRotation = transform.rotation;
            if (nightVision)
            {
                nightVisionIntensity = nightVision.intensity;
                nightVision.enabled = false;
            }
            time = Random.Range(0f, sweepSeconds);
            Tick(0f);
        }

        public void Tick(float delta)
        {
            time += delta;
            sweepAngle = Mathf.Sin(time * Mathf.PI * 2 / sweepSeconds) * sweep;
            var center = transform.rotation * Quaternion.Inverse(restModelRotation) * restRotation;
            feed.transform.rotation = Quaternion.AngleAxis(sweepAngle, Vector3.up) * center;
        }

        public void View(bool enabled)
        {
            if (!enabled) SetLowLight(0);
            if (feed.enabled == enabled) return;
            feed.enabled = enabled;
            SideLog.Info(this, showDebug, nameof(View), enabled ? "Live" : "Off");
        }

        public void SetLowLight(float blend)
        {
            if (lowLightBlend == blend) return;
            lowLightBlend = blend;
            if (nightVision)
            {
                nightVision.intensity = nightVisionIntensity * blend;
                if (nightVision.enabled != (blend > 0)) nightVision.enabled = blend > 0;
            }
        }

        void OnDrawGizmos()
        {
            if (!feed) return;
            var origin = feed.transform.position;
            float radius = Mathf.Tan(feed.fieldOfView * .5f * Mathf.Deg2Rad) * gizmoRange;
            var forward = feed.transform.forward;
            var previous = origin + forward * gizmoRange + feed.transform.right * radius;
            Gizmos.color = Color.green;
            for (int i = 1; i <= 32; i++)
            {
                float angle = i * Mathf.PI * 2 / 32;
                var point = origin + forward * gizmoRange +
                    (feed.transform.right * Mathf.Cos(angle) + feed.transform.up * Mathf.Sin(angle)) * radius;
                Gizmos.DrawLine(previous, point);
                if (i % 8 == 0) Gizmos.DrawLine(origin, point);
                previous = point;
            }
            for (int i = 0; i < 16; i += 2)
                Gizmos.DrawLine(origin + forward * (gizmoRange * i / 16), origin + forward * (gizmoRange * (i + 1) / 16));

            Gizmos.color = Color.yellow;
            previous = SweepPoint(-sweep);
            Gizmos.DrawLine(origin, previous);
            for (int i = 1; i <= 24; i++)
            {
                var point = SweepPoint(Mathf.Lerp(-sweep, sweep, i / 24f));
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
            Gizmos.DrawLine(origin, previous);

            Vector3 SweepPoint(float yaw)
            {
                var heading = Vector3.ProjectOnPlane(feed.transform.forward, Vector3.up).normalized;
                return origin + Quaternion.AngleAxis(yaw, Vector3.up) * heading * gizmoRange;
            }
        }
    }
}
