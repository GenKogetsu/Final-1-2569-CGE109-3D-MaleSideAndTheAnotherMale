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
        [SerializeField, Min(0)] float breathingHeight = .05f;
        [SerializeField, Min(.1f)] float breathingPeriod = 1.8f;
        [SerializeField] InputActionReference look, phone, hide, torch, pause;
        [SerializeField] bool showDebug;
        [ShowNonSerializedField] bool phoneOpen, hidden, flashlightOn;
        float yaw, pitch;
        float breathingPhase;
        Vector3 breathingOffset;
        Camera jumpscareCamera;
        PhonePresentation phonePresentation;
        [SerializeField] Animator playerAnimator;
        static readonly int PhoneOpenParameter = Animator.StringToHash("PhoneOpen");
        static readonly int FlashlightParameter = Animator.StringToHash("FlashlightOn");
        static readonly int PhoneIdle = Animator.StringToHash("Base Layer.Idle");
        static readonly int PhoneRaised = Animator.StringToHash("Base Layer.Raised");
        static readonly int FlashlightIdle = Animator.StringToHash("Flashlight.Idle");
        float originalFov, originalNearClip;
        Quaternion jumpscareAim;
        float shakeTime;
        const float DeskExitDuration = .42f;
        const float HideDuration = .25f;
        Vector3 hideStart;
        float hideElapsed = HideDuration;
        bool openPhoneAfterDeskExit;
        Vector3 exitStart;
        float exitElapsed;
        int suppressTorchFrame = -1;

        public Vector3 PlayerPosition => eye.position - breathingOffset;
#if UNITY_EDITOR
        internal Vector3 DebugAttackPosition => new Vector3(eye.position.x, seated.position.y, eye.position.z) +
            Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized * 1.1f - Vector3.up * 1.46f;
#endif
        public bool PhoneOpen => phoneOpen;
        public bool Hidden => hidden;
        internal bool NeedsDeskExit => hidden || (PlayerPosition - seated.position).sqrMagnitude > .0001f;
        public bool FlashlightOn => flashlightOn;

        void Awake()
        {
            phonePresentation = FindAnyObjectByType<PhonePresentation>(FindObjectsInactive.Include);
            SetFlashlight(false);
        }

        void SetFlashlight(bool on)
        {
            flashlightOn = on;
            flashlight.enabled = on && !playerAnimator;
            if (playerAnimator) playerAnimator.SetBool(FlashlightParameter, on);
        }

        void SyncPlayerTools()
        {
            if (!playerAnimator) return;
            playerAnimator.SetBool(PhoneOpenParameter, phoneOpen);
            playerAnimator.SetBool(FlashlightParameter, flashlightOn);
            var state = playerAnimator.GetCurrentAnimatorStateInfo(1);
            flashlight.enabled = flashlightOn && state.IsName("Flashlight.Raised")
                && state.normalizedTime >= .95f && !playerAnimator.IsInTransition(1);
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
            ClearBreathing();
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
            SyncPlayerTools();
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
            if (debugWindow && debugWindow.Tick(this, pause.action.WasPressedThisFrame())) return;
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
                ToggleHide();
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
            hideElapsed = Mathf.Min(HideDuration, hideElapsed + Time.deltaTime);
            var position = Vector3.Lerp(hideStart, anchor.position, Mathf.SmoothStep(0, 1, hideElapsed / HideDuration));
            breathingPhase = Mathf.Repeat(breathingPhase + Time.deltaTime / breathingPeriod, 1);
            float breath = Mathf.Sin(breathingPhase * Mathf.PI * 2);
            breathingOffset = Vector3.up * (breath * breathingHeight);
            eye.position = position + breathingOffset;
            eye.rotation = anchor.rotation * Quaternion.Euler(pitch, yaw, 0);

            if (openPhoneAfterDeskExit && hideElapsed >= HideDuration)
                TogglePhone();
        }

        void ToggleHide()
        {
            hideStart = PlayerPosition;
            hideElapsed = 0;
            hidden = !hidden;
            CloseTools();
            sideDirector.Audio.PlayHide(hidden);
            SideLog.Info(this, showDebug, nameof(Update), hidden ? "Under desk" : "Seated");
        }

        void ClearBreathing()
        {
            if (eye) eye.position -= breathingOffset;
            breathingOffset = Vector3.zero;
            breathingPhase = 0;
        }

        internal void PrepareForJumpscare()
        {
            ClearBreathing();
            ResetPlayerPose();
        }

        void ResetPlayerPose()
        {
            if (!playerAnimator || !playerAnimator.isInitialized) return;
            playerAnimator.SetBool(PhoneOpenParameter, false);
            playerAnimator.SetBool(FlashlightParameter, false);
            playerAnimator.Play(PhoneIdle, 0, 0);
            playerAnimator.Play(FlashlightIdle, 1, 0);
            playerAnimator.Update(0);
        }

        internal void BeginDeskExit()
        {
            hidden = false;
            ClearBreathing();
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
            if (!sideDirector.Working || phoneOpen || hidden || !HasPower()) return;
            SetFlashlight(!flashlightOn);
            sideDirector.Audio.PlayFlashlight(flashlightOn);
        }

        public void TogglePhone()
        {
            if (!sideDirector.Working) return;
            if (!HasPower())
            {
                openPhoneAfterDeskExit = false;
                return;
            }
            if (hidden)
            {
                ToggleHide();
                openPhoneAfterDeskExit = true;
                return;
            }
            if (openPhoneAfterDeskExit && hideElapsed < HideDuration) return;
            if (phonePresentation && !phonePresentation.IsSettled(phoneOpen)) return;
            if (playerAnimator)
            {
                var state = playerAnimator.GetCurrentAnimatorStateInfo(0);
                if (playerAnimator.IsInTransition(0) || state.fullPathHash != (phoneOpen ? PhoneRaised : PhoneIdle)
                    || (phoneOpen && state.normalizedTime < 1)) return;
            }
            phoneOpen = !phoneOpen;
            openPhoneAfterDeskExit = false;
            if (playerAnimator) playerAnimator.SetBool(PhoneOpenParameter, phoneOpen);
            SetFlashlight(false);
            sideDirector.Audio.SetPhoneOpen(phoneOpen);
            SyncCursor();
        }

        public void CloseTools()
        {
            openPhoneAfterDeskExit = false;
            if (phoneOpen) sideDirector.Audio.StopFeed();
            phoneOpen = false;
            if (playerAnimator) playerAnimator.SetBool(PhoneOpenParameter, false);
            SetFlashlight(false);
            SyncCursor();
        }

        public void ResetOffice()
        {
            RestoreLens();
            hidden = false;
            yaw = pitch = 0;
            hideElapsed = HideDuration;
            ClearBreathing();
            eye.SetPositionAndRotation(seated.position, seated.rotation);
            CloseTools();
            ResetPlayerPose();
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
