using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class ShiftCanvas : MonoBehaviour
    {
        [SerializeField] ShiftDirector shift;
        [SerializeField] OfficeControls office;
        [SerializeField] VentLocks vents;
        [SerializeField] PhaseThreat phaseEnemy;
        [SerializeField] SecurityCamera[] cameras;
        [SerializeField] GameObject hud, phone, pause, outcome, pursuit, shockPanel;
        [SerializeField] TMP_Text clock, battery, officeHint, cameraName, phase, ventA, ventB, result, reason;
        [SerializeField] TMP_Text shockLabel, pursuitLabel;
        [SerializeField] Button shock, lockA, lockB;
        [SerializeField] bool showDebug;
        [SerializeField] PhonePresentation phonePresentation;
        [Header("UI Text")]
        [SerializeField] string pursuitFormat = "{0}  /  CONTAINMENT LOST";
        [SerializeField] string completeTitle = "Shift complete", gameOverTitle = "Game over";
        [SerializeField] string unlockedFormat = "Side {0} is unlocked.", allCompleteText = "All seven Sides complete.";
        [SerializeField] string batteryText = "Battery";
        [SerializeField] string hiddenHint = "UNDER DESK  ·  Q / Mouse Forward to rise";
        [SerializeField] string phoneHint = "E / Right Click to put the phone away";
        [SerializeField] string offlineHint = "PHONE OFFLINE  ·  Q / Mouse Forward to hide";
        [SerializeField] string controlsHint = "E  CCTV     F  FLASHLIGHT     Q  HIDE     ESC  PAUSE";
        [SerializeField] string cameraFormat = "CAM {0:00}  /  FLOOR {1}  /  {2}";
        [SerializeField] string shockFormat = "SHOCK {0}", phaseFormat = "Presence phase {0} / 4";
        [SerializeField] string lockingFormat = "LOCKING {0} · {1:0.0}s";
        [SerializeField] string lockedFormat = "DUCT {0} LOCKED", lockFormat = "LOCK DUCT {0}";
        int cameraIndex, liveIndex = -1;
        public int CameraIndex => cameraIndex;
        public SecurityCamera CurrentCamera => cameras[cameraIndex];
        bool ViewingShockCamera => phaseEnemy.ShockCamera ? CurrentCamera == phaseEnemy.ShockCamera : CurrentCamera.Number == 9;

        void LateUpdate()
        {
            var status = shift.Status;
            var working = shift.Working;
            bool viewing = working && office.PhoneOpen;
            Set(pause, status == ShiftStatus.Paused);
            Set(pursuit, status == ShiftStatus.Pursuit);
            Set(outcome, status is ShiftStatus.Survived or ShiftStatus.Lost);
            Set(hud, working && !viewing);
            if (phonePresentation) phonePresentation.SetVisible(viewing);
            else Set(phone, viewing);
            SetLive(viewing ? cameraIndex : -1);
            if (pursuitLabel) pursuitLabel.text = string.Format(pursuitFormat, phaseEnemy.LocationName.ToUpperInvariant());

            if (!working)
            {
                if (status == ShiftStatus.Survived)
                {
                    result.text = completeTitle;
                    reason.text = shift.Side < ShiftTuning.FinalSide
                        ? string.Format(unlockedFormat, shift.Side + 1) : allCompleteText;
                }
                else if (status == ShiftStatus.Lost)
                {
                    result.text = gameOverTitle;
                    reason.text = shift.LossReason;
                }
                return;
            }

            clock.text = shift.Clock;
            battery.text = batteryText;
            officeHint.text = office.Hidden ? hiddenHint
                : viewing ? phoneHint
                : shift.Battery == 0 ? offlineHint
                : controlsHint;
            if (!viewing) return;

            var current = cameras[cameraIndex];
            cameraName.text = string.Format(cameraFormat, current.Number, current.Floor, current.RoomName);
            Set(shockPanel, ViewingShockCamera);
            if (shockLabel) shockLabel.text = string.Format(shockFormat, phaseEnemy.LocationName.ToUpperInvariant());
            phase.text = string.Format(phaseFormat, phaseEnemy.Phase);
            shock.interactable = CanShock();
            ShowVent(0, "A", lockA, ventA);
            ShowVent(1, "B", lockB, ventB);
        }

        void Update()
        {
            if (!shift.Simulating) return;
            foreach (var camera in cameras) camera.Tick(Time.deltaTime);
        }

        bool CanShock() => shift.Working && office.PhoneOpen && ViewingShockCamera
            && phaseEnemy.Phase is >= 1 and <= 3 && shift.Battery >= shift.Tuning.shockCost;

        void ShowVent(int route, string name, Button button, TMP_Text label)
        {
            bool locked = vents.LockedRoute == route;
            bool locking = vents.PendingRoute == route;
            button.interactable = !locked && !locking;
            if (locking)
            {
                float seconds = Mathf.Ceil(vents.RemainingLockTime * 10) / 10;
                label.text = string.Format(lockingFormat, name, seconds);
            }
            else label.text = string.Format(locked ? lockedFormat : lockFormat, name);
        }

        public void SelectCamera(int index)
        {
            if (!shift.Working || !office.PhoneOpen || index < 0 || index >= cameras.Length) return;
            if (index != cameraIndex) shift.Audio.PlayCameraSwitch();
            cameraIndex = index;
            SetLive(index);
            ShiftLog.Info(this, showDebug, nameof(SelectCamera), cameras[index].name);
        }

        public void Shock()
        {
            if (CanShock()) phaseEnemy.TryShock();
        }

        void SetLive(int index)
        {
            if (index == liveIndex) return;
            if (liveIndex >= 0) cameras[liveIndex].View(false);
            liveIndex = index;
            if (liveIndex >= 0) cameras[liveIndex].View(true);
        }

        static void Set(GameObject panel, bool visible)
        {
            if (panel.activeSelf != visible) panel.SetActive(visible);
        }
    }
}
