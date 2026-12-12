using NaughtyAttributes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MaleSide
{
    public sealed class OfficeControls : MonoBehaviour
    {
        [SerializeField] ShiftDirector shift;
        [SerializeField] Transform eye, seated, underDesk;
        [SerializeField] Light flashlight;
        [SerializeField] AudioSettingsCanvas audioSettings;
        [SerializeField] float sensitivity = .13f;
        [SerializeField] InputActionReference look, phone, hide, torch, pause;
        [SerializeField] bool showDebug;
        [ShowNonSerializedField] bool phoneOpen, hidden, flashlightOn;
        float yaw, pitch;
        int suppressTorchFrame = -1;

        public bool PhoneOpen => phoneOpen;
        public bool Hidden => hidden;
        public bool FlashlightOn => flashlightOn;

        void OnEnable()
        {
            look.action.Enable();
            phone.action.Enable();
            hide.action.Enable();
            torch.action.Enable();
            pause.action.Enable();
        }

        void OnDisable()
        {
            look.action.Disable();
            phone.action.Disable();
            hide.action.Disable();
            torch.action.Disable();
            pause.action.Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Update()
        {
            if (pause.action.WasPressedThisFrame())
            {
                if (audioSettings && audioSettings.IsOpen) audioSettings.Close();
                else if (shift.Working || shift.Status == ShiftStatus.Paused) shift.TogglePause();
                return;
            }
            if (!shift.Working) return;
            if (hide.action.WasPressedThisFrame())
            {
                hidden = !hidden;
                CloseTools();
                shift.Audio.PlayHide(hidden);
                ShiftLog.Info(this, showDebug, nameof(Update), hidden ? "Under desk" : "Seated");
            }
            if (phone.action.WasPressedThisFrame()) TogglePhone();
            if (Time.frameCount != suppressTorchFrame && torch.action.WasPressedThisFrame() &&
                !phoneOpen && !hidden && shift.Battery > 0)
            {
                flashlightOn = !flashlightOn;
                flashlight.enabled = flashlightOn;
                shift.Audio.PlayFlashlight(flashlightOn);
            }

            if (!phoneOpen)
            {
                var delta = look.action.ReadValue<Vector2>() * sensitivity;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -75, 75);
            }
            var anchor = hidden ? underDesk : seated;
            eye.position = Vector3.Lerp(eye.position, anchor.position, 1 - Mathf.Exp(-16 * Time.deltaTime));
            eye.rotation = anchor.rotation * Quaternion.Euler(pitch, yaw, 0);
        }

        public void TogglePhone()
        {
            if (!shift.Working || hidden || shift.Battery <= 0) return;
            phoneOpen = !phoneOpen;
            flashlightOn = flashlight.enabled = false;
            shift.Audio.SetPhoneOpen(phoneOpen);
            SyncCursor();
        }

        public void CloseTools()
        {
            if (phoneOpen) shift.Audio.StopFeed();
            phoneOpen = flashlightOn = flashlight.enabled = false;
            SyncCursor();
        }

        public void ResetOffice()
        {
            hidden = false;
            yaw = pitch = 0;
            eye.SetPositionAndRotation(seated.position, seated.rotation);
            CloseTools();
        }

        public void SyncCursor()
        {
            var free = !shift.Simulating || phoneOpen;
            if (!free && Cursor.lockState != CursorLockMode.Locked) suppressTorchFrame = Time.frameCount;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }
}
