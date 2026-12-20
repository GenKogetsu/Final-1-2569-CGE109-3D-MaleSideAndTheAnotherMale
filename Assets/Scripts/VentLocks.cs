using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public sealed class VentLocks : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("shift"), SerializeField] SideDirector sideDirector;
        [SerializeField] OfficeControls office;
        [SerializeField] AudioManager audioManager;
        [SerializeField] AudioSource latch;
        [SerializeField, Min(0)] float lockDuration = 2f;
        [SerializeField] bool showDebug;
        [ShowNonSerializedField] int lockedRoute = -1;
        [ShowNonSerializedField] int pendingRoute = -1;
        [ShowNonSerializedField] float remainingLockTime;
        public int LockedRoute => lockedRoute;
        public int PendingRoute => pendingRoute;
        public float RemainingLockTime => remainingLockTime;

        public void Select(int route)
        {
            if (!sideDirector.Working || !office.PhoneOpen || route is < 0 or > 1 ||
                lockedRoute == route || pendingRoute == route) return;
            pendingRoute = route;
            remainingLockTime = lockDuration;
            if (remainingLockTime <= 0) Complete();
            else audioManager.StartMotor();
            SideLog.Info(this, showDebug, nameof(Select), $"Lock requested for duct {(route == 0 ? "A" : "B")}");
        }

        public void Tick(float delta)
        {
            if (pendingRoute < 0) return;
            remainingLockTime = Mathf.Max(0, remainingLockTime - delta);
            if (remainingLockTime == 0) Complete();
        }

        void Complete()
        {
            lockedRoute = pendingRoute;
            pendingRoute = -1;
            audioManager.StopMotor();
            audioManager.Play(latch);
            SideLog.Info(this, showDebug, nameof(Complete), $"Locked duct {(lockedRoute == 0 ? "A" : "B")}");
        }

        public void ResetLocks()
        {
            lockedRoute = pendingRoute = -1;
            remainingLockTime = 0;
        }
    }
}
