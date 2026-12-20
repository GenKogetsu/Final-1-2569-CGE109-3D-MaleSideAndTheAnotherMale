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
        Camera jumpscareCamera;
        GameObject deskPhone, heldPhone;
        float originalFov, originalNearClip;
        Quaternion jumpscareAim;
        float shakeTime;
        const float DeskExitDuration = .42f;
        Vector3 exitStart;
        float exitElapsed;
        int suppressTorchFrame = -1;

        public Vector3 PlayerPosition => eye.position;
#if UNITY_EDITOR
        internal Vector3 DebugAttackPosition => new Vector3(eye.position.x, seated.position.y, eye.position.z) +
            Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized * 1.1f - Vector3.up * 1.46f;
#endif
        public bool PhoneOpen => phoneOpen;
        public bool Hidden => hidden;
        internal bool NeedsDeskExit => hidden || (eye.position - seated.position).sqrMagnitude > .0001f;
        public bool FlashlightOn => flashlightOn;

        void Awake()
        {
            deskPhone = GameObject.Find("Telephone");
            if (!deskPhone) return;

            heldPhone = new GameObject("Held Phone", typeof(Animator));
            heldPhone.SetActive(false);
            heldPhone.transform.SetParent(eye, false);
            heldPhone.transform.localPosition = new Vector3(.21f, -.18f, .39f);
            var grip = new GameObject("Grip").transform;
            grip.SetParent(heldPhone.transform, false);
            var model = Instantiate(deskPhone.transform, grip, false);
            model.localScale = deskPhone.transform.lossyScale;
            model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(-90, 0, -8));
            foreach (var part in model.GetComponentsInChildren<Transform>())
                part.gameObject.isStatic = false;
            foreach (var part in model.GetComponentsInChildren<Renderer>())
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            flashlight.transform.SetParent(grip, false);
            var emitter = new Vector3(-.02f, .08f, .012f);
            flashlight.transform.SetLocalPositionAndRotation(emitter,
                Quaternion.LookRotation(Vector3.forward * 5 - heldPhone.transform.localPosition - emitter));
            heldPhone.GetComponent<Animator>().runtimeAnimatorController =
                Resources.Load<RuntimeAnimatorController>("HeldPhone");
        }

        void SetFlashlight(bool on)
        {
            flashlightOn = flashlight.enabled = on;
            if (!heldPhone) return;
            deskPhone.SetActive(!on);
            heldPhone.SetActive(on);
        }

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
            if (flashlightOn && flashlight) SetFlashlight(false);
            RestoreLens();
            look.action.Disable();
            phone.action.Disable();
            hide.action.Disable();
            torch.action.Disable();
            pause.action.Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void LateUpdate()
        {
            var threat = sideDirector.JumpscareThreat;
            if (!threat)
            {
                RestoreLens();
                return;
            }

            // Follow the animated head after the Animator has evaluated this frame.
            var direction = threat.JumpscareFocus - eye.position;
            float distance = direction.magnitude;
            if (distance < .03f) return;
            if (!jumpscareCamera)
            {
                jumpscareAim = eye.rotation;
                shakeTime = 0;
                if (!eye.TryGetComponent(out jumpscareCamera)) return;
                originalFov = jumpscareCamera.fieldOfView;
                originalNearClip = jumpscareCamera.nearClipPlane;
                jumpscareCamera.nearClipPlane = Mathf.Min(originalNearClip, .03f);
            }

            jumpscareAim = Quaternion.Slerp(jumpscareAim, Quaternion.LookRotation(direction),
                1 - Mathf.Exp(-24 * Time.deltaTime));
            shakeTime += Time.deltaTime;
            float strength = .24f + .32f * Mathf.Exp(-5 * shakeTime);
            eye.rotation = jumpscareAim * Quaternion.Euler(
                strength * Mathf.Sin(57 * shakeTime),
                strength * Mathf.Sin(43 * shakeTime),
                strength * .5f * Mathf.Sin(35 * shakeTime));

            const float frameHeight = .48f;
            float fov = 2 * Mathf.Atan(frameHeight / (2 * distance)) * Mathf.Rad2Deg;
            float target = Mathf.Min(originalFov, Mathf.Clamp(fov, 14f, 55f));
            jumpscareCamera.fieldOfView = Mathf.Lerp(jumpscareCamera.fieldOfView, target,
                1 - Mathf.Exp(-12 * Time.deltaTime));
        }

        void RestoreLens()
        {
            if (!jumpscareCamera) return;
            eye.rotation = jumpscareAim;
            jumpscareCamera.fieldOfView = originalFov;
            jumpscareCamera.nearClipPlane = originalNearClip;
            jumpscareCamera = null;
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
            if (sideDirector.JumpscareThreat) return;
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
                !phoneOpen) ToggleFlashlight();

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

        internal void BeginDeskExit()
        {
            hidden = false;
            exitStart = eye.position;
            exitElapsed = 0;
            sideDirector.Audio.PlayHide(false);
        }

        internal bool TickDeskExit(float delta)
        {
            exitElapsed += delta;
            float t = Mathf.Clamp01(exitElapsed / DeskExitDuration);
            // Pull clear of the desk before lifting the camera back to seated height.
            var position = Vector3.Lerp(exitStart, seated.position, Mathf.SmoothStep(0, 1, t / .62f));
            position.y = Mathf.Lerp(exitStart.y, seated.position.y, Mathf.SmoothStep(0, 1, (t - .38f) / .62f));
            eye.position = t >= 1 ? seated.position : position;
            return t >= 1;
        }

        bool HasPower()
        {
            if (sideDirector.Battery > 0) return true;
            sideDirector.Audio.PlayPowerDenied();
            return false;
        }

        void ToggleFlashlight()
        {
            if (!HasPower() || hidden) return;
            SetFlashlight(!flashlightOn);
            sideDirector.Audio.PlayFlashlight(flashlightOn);
        }

        public void TogglePhone()
        {
            if (!sideDirector.Working || !HasPower() || hidden) return;
            phoneOpen = !phoneOpen;
            SetFlashlight(false);
            sideDirector.Audio.SetPhoneOpen(phoneOpen);
            SyncCursor();
        }

        public void CloseTools()
        {
            if (phoneOpen) sideDirector.Audio.StopFeed();
            phoneOpen = false;
            SetFlashlight(false);
            SyncCursor();
        }

        public void ResetOffice()
        {
            RestoreLens();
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
