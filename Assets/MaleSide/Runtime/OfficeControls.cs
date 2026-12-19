using NaughtyAttributes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MaleSide
{
    public sealed class OfficeControls : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("shift"), SerializeField] SideDirector sideDirector;
        [SerializeField] Transform eye, seated, underDesk;
        [SerializeField] Light flashlight;
        [SerializeField] AudioSettingsCanvas audioSettings;
        [SerializeField] DebugWindow debugWindow;
        [SerializeField] float sensitivity = .13f;
        [SerializeField] InputActionReference look, phone, hide, torch, pause;
        [SerializeField] bool showDebug;
        [ShowNonSerializedField] bool phoneOpen, hidden, flashlightOn;
        float yaw, pitch;
        int suppressTorchFrame = -1;

        public Vector3 PlayerPosition => eye.position;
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
#if UNITY_EDITOR
            if (debugWindow)
            {
                debugWindow.Tick(this);
                if (debugWindow.IsOpen) return;
            }
#endif
            if (sideDirector.JumpscareThreat)
            {
                var direction = sideDirector.JumpscareThreat.JumpscareFocus - eye.position;
                if (direction.sqrMagnitude > .001f)
                    eye.rotation = Quaternion.Slerp(eye.rotation, Quaternion.LookRotation(direction), 1 - Mathf.Exp(-14 * Time.deltaTime));
                return;
            }
            if (pause.action.WasPressedThisFrame())
            {
                if (audioSettings && audioSettings.IsOpen) audioSettings.Close();
                else if (sideDirector.Working || sideDirector.Status == SideStatus.Paused) sideDirector.TogglePause();
                return;
            }
            if (!sideDirector.Working) return;
            if (hide.action.WasPressedThisFrame())
            {
                hidden = !hidden;
                CloseTools();
                sideDirector.Audio.PlayHide(hidden);
                SideLog.Info(this, showDebug, nameof(Update), hidden ? "Under desk" : "Seated");
            }
            if (phone.action.WasPressedThisFrame()) TogglePhone();
            if (Time.frameCount != suppressTorchFrame && torch.action.WasPressedThisFrame() &&
                !phoneOpen && !hidden && sideDirector.Battery > 0)
            {
                flashlightOn = !flashlightOn;
                flashlight.enabled = flashlightOn;
                sideDirector.Audio.PlayFlashlight(flashlightOn);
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
            if (!sideDirector.Working || hidden || sideDirector.Battery <= 0) return;
            phoneOpen = !phoneOpen;
            flashlightOn = flashlight.enabled = false;
            sideDirector.Audio.SetPhoneOpen(phoneOpen);
            SyncCursor();
        }

        public void CloseTools()
        {
            if (phoneOpen) sideDirector.Audio.StopFeed();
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
            var free = !sideDirector.Simulating || phoneOpen;
#if UNITY_EDITOR
            free |= debugWindow && debugWindow.IsOpen;
#endif
            if (!free && Cursor.lockState != CursorLockMode.Locked) suppressTorchFrame = Time.frameCount;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }
}
