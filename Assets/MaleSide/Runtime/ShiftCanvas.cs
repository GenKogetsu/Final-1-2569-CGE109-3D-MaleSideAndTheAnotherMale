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
        [SerializeField] GameObject briefing, hud, phone, pause, outcome, pursuit, shockPanel;
        [SerializeField] TMP_Text clock, battery, officeHint, cameraName, phase, ventA, ventB, result, reason;
        [SerializeField] TMP_Text shockLabel, pursuitLabel;
        [SerializeField] Button shock, lockA, lockB;
        [SerializeField] Button[] sides;
        [SerializeField] bool showDebug;
        int cameraIndex, liveIndex = -1;
        public int CameraIndex => cameraIndex;
        public SecurityCamera CurrentCamera => cameras[cameraIndex];
        bool ViewingShockCamera => phaseEnemy.ShockCamera ? CurrentCamera == phaseEnemy.ShockCamera : CurrentCamera.Number == 9;

        void LateUpdate()
        {
            var status = shift.Status;
            var working = shift.Working;
            bool viewing = working && office.PhoneOpen;
            if (status == ShiftStatus.Briefing) cameraIndex = 0;
            Set(briefing, status == ShiftStatus.Briefing);
            Set(pause, status == ShiftStatus.Paused);
            Set(pursuit, status == ShiftStatus.Pursuit);
            Set(outcome, status is ShiftStatus.Survived or ShiftStatus.Lost);
            Set(hud, working && !viewing);
            Set(phone, viewing);
            SetLive(viewing ? cameraIndex : -1);
            if (pursuitLabel) pursuitLabel.text = $"{phaseEnemy.LocationName.ToUpperInvariant()}  /  CONTAINMENT LOST";

            for (int i = 0; i < sides.Length; i++) sides[i].interactable = i < shift.HighestUnlocked;
            if (!working)
            {
                if (status == ShiftStatus.Survived)
                {
                    result.text = "Shift complete";
                    reason.text = shift.Side < ShiftTuning.FinalSide
                        ? $"Side {shift.Side + 1} is unlocked." : "All seven Sides complete.";
                }
                else if (status == ShiftStatus.Lost)
                {
                    result.text = "Game over";
                    reason.text = shift.LossReason;
                }
                return;
            }

            clock.text = shift.Clock;
            battery.text = $"Battery {Mathf.CeilToInt(shift.Battery)}%";
            officeHint.text = office.Hidden ? "UNDER DESK  ·  Q / Mouse Forward to rise"
                : viewing ? "E / Right Click to put the phone away"
                : shift.Battery == 0 ? "PHONE OFFLINE  ·  Q / Mouse Forward to hide"
                : "E  CCTV     F  FLASHLIGHT     Q  HIDE     ESC  PAUSE";
            if (!viewing) return;

            var current = cameras[cameraIndex];
            cameraName.text = $"CAM {current.Number:00}  /  FLOOR {current.Floor}  /  {current.RoomName}";
            Set(shockPanel, ViewingShockCamera);
            if (shockLabel) shockLabel.text = $"SHOCK {phaseEnemy.LocationName.ToUpperInvariant()}";
            phase.text = $"Presence phase {phaseEnemy.Phase} / 4";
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
                label.text = $"LOCKING {name} · {seconds:0.0}s";
            }
            else label.text = locked ? $"DUCT {name} LOCKED" : $"LOCK DUCT {name}";
        }

        public void SelectCamera(int index)
        {
            if (!shift.Working || !office.PhoneOpen || index < 0 || index >= cameras.Length) return;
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
