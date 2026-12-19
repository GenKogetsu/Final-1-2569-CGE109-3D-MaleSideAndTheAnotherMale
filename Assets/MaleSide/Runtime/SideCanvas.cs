using TMPro;
using Kogetsu.Library.DesignPatternCore;
using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class SideCanvas : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("shift"), SerializeField] SideDirector sideDirector;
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
        [Header("Blackout and game over")]
        [SerializeField] RawImage liveFeed, deathNoise;
        [SerializeField] Material lowLightMaterial, deathNoiseMaterial;
        [SerializeField] CanvasGroup outcomeGroup;
        [SerializeField, Min(.1f)] float resultFadeSeconds = .7f;
        const float DeathNoiseSeconds = 2f;
        Texture normalFeedTexture;
        RenderTexture lowLightFrame, deathNoiseFrame;
        EventBus eventBus;
        float gameOverTime = -1;
        [Header("UI Text")]
        [SerializeField] string pursuitFormat = "{0}  /  CONTAINMENT LOST";
        [SerializeField] string completeTitle = "Side complete", gameOverTitle = "Game over";
        [SerializeField] string unlockedFormat = "Side {0} is unlocked.", allCompleteText = "All seven Sides complete.";
        [SerializeField] string batteryText = "Battery";
        [SerializeField] string hiddenHint = "UNDER DESK  ·  Q / Mouse Forward to rise";
        [SerializeField] string phoneHint = "E / Right Click to put the phone away";
        [SerializeField] string offlineHint = "PHONE OFFLINE  ·  Q / Mouse Forward to hide";
        [SerializeField] string controlsHint = "E  CCTV     F  FLASHLIGHT     Q  HIDE     ESC  PAUSE";
        [SerializeField] string cameraFormat = "CAM {0:00}  /  FLOOR {1}  /  {2}";
        [SerializeField] string shockFormat = "SHOCK {0}";
        [SerializeField] string lockingFormat = "LOCKING {0} · {1:0.0}s";
        [SerializeField] string lockedFormat = "DUCT {0} LOCKED", lockFormat = "LOCK DUCT {0}";
        int cameraIndex, liveIndex = -1;
        public int CameraIndex => cameraIndex;
        public SecurityCamera CurrentCamera => cameras[cameraIndex];
        bool ViewingShockCamera => phaseEnemy.ShockCamera ? CurrentCamera == phaseEnemy.ShockCamera : CurrentCamera.Number == 9;

        void Awake()
        {
            if (phase) phase.gameObject.SetActive(false);
            if (liveFeed) normalFeedTexture = liveFeed.texture;
            if (!outcomeGroup && outcome)
            {
                outcomeGroup = outcome.GetComponent<CanvasGroup>();
                if (!outcomeGroup) outcomeGroup = outcome.AddComponent<CanvasGroup>();
            }
            if (deathNoise)
            {
                deathNoise.material = null;
                deathNoise.gameObject.SetActive(false);
            }
        }

        void OnEnable()
        {
            eventBus = EventBus.Instance;
            if (eventBus) eventBus.Subscribe<GameoverEvent>(OnGameOver);
        }

        void OnDisable()
        {
            if (eventBus) eventBus.Unsubscribe<GameoverEvent>(OnGameOver);
            if (liveFeed) liveFeed.texture = normalFeedTexture;
        }

        void OnDestroy()
        {
            ReleaseFrame(lowLightFrame);
            ReleaseFrame(deathNoiseFrame);
        }

        static void ReleaseFrame(RenderTexture frame)
        {
            if (!frame) return;
            frame.Release();
            Destroy(frame);
        }

        void OnGameOver(GameoverEvent notification)
        {
            gameOverTime = Time.unscaledTime;
            if (deathNoise) deathNoise.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            var status = sideDirector.Status;
            var working = sideDirector.Working;
            bool viewing = working && office.PhoneOpen;
            Set(pause, status == SideStatus.Paused);
            Set(pursuit, status == SideStatus.Pursuit);
            UpdateOutcome(status);
            Set(hud, working && !viewing);
            if (phonePresentation) phonePresentation.SetVisible(viewing);
            else Set(phone, viewing);
            SetLive(viewing ? cameraIndex : -1);
            UpdateCctv(viewing);
            if (pursuitLabel) pursuitLabel.text = string.Format(pursuitFormat, phaseEnemy.LocationName.ToUpperInvariant());

            if (!working)
            {
                if (status == SideStatus.Survived)
                {
                    result.text = completeTitle;
                    reason.text = sideDirector.Side < SideTuning.FinalSide
                        ? string.Format(unlockedFormat, sideDirector.Side + 1) : allCompleteText;
                }
                else if (status == SideStatus.Lost)
                {
                    result.text = gameOverTitle;
                    reason.text = sideDirector.LossReason;
                }
                return;
            }

            clock.text = sideDirector.Clock;
            battery.text = batteryText;
            officeHint.text = office.Hidden ? hiddenHint
                : viewing ? phoneHint
                : sideDirector.Battery == 0 ? offlineHint
                : controlsHint;
            if (!viewing) return;

            var current = cameras[cameraIndex];
            cameraName.text = string.Format(cameraFormat, current.Number, current.Floor, current.RoomName);
            Set(shockPanel, ViewingShockCamera);
            if (shockLabel) shockLabel.text = string.Format(shockFormat, phaseEnemy.LocationName.ToUpperInvariant());
            shock.interactable = CanShock();
            ShowVent(0, "A FRONT", lockA, ventA);
            ShowVent(1, "B SIDE", lockB, ventB);
        }

        void UpdateCctv(bool viewing)
        {
            bool lowLight = viewing && sideDirector.BlackoutActive;
            if (viewing) CurrentCamera.SetLowLight(lowLight);
            if (!liveFeed || !normalFeedTexture || !lowLightMaterial) return;
            if (!lowLight)
            {
                liveFeed.texture = normalFeedTexture;
                return;
            }
            if (!lowLightFrame)
            {
                lowLightFrame = new RenderTexture(normalFeedTexture.width, normalFeedTexture.height, 0, RenderTextureFormat.ARGB32);
                lowLightFrame.name = "Blackout CCTV Frame";
            }
            Graphics.Blit(normalFeedTexture, lowLightFrame, lowLightMaterial, 0);
            liveFeed.texture = lowLightFrame;
        }

        void DrawDeathNoise()
        {
            if (!deathNoise || !deathNoiseMaterial) return;
            if (!deathNoiseFrame)
            {
                deathNoiseFrame = new RenderTexture(640, 360, 0, RenderTextureFormat.ARGB32);
                deathNoiseFrame.name = "Game Over Pixel Noise Frame";
                deathNoiseFrame.filterMode = FilterMode.Point;
            }
            Graphics.Blit(Texture2D.whiteTexture, deathNoiseFrame, deathNoiseMaterial, 0);
            deathNoise.texture = deathNoiseFrame;
        }

        void UpdateOutcome(SideStatus status)
        {
            if (status != SideStatus.Lost)
            {
                gameOverTime = -1;
                if (deathNoise) deathNoise.gameObject.SetActive(false);
                Set(outcome, status == SideStatus.Survived);
                if (outcomeGroup)
                {
                    outcomeGroup.alpha = 1;
                    outcomeGroup.interactable = outcomeGroup.blocksRaycasts = true;
                }
                return;
            }

            if (gameOverTime < 0) OnGameOver(default);
            float elapsed = Time.unscaledTime - gameOverTime;
            bool showResult = elapsed >= DeathNoiseSeconds;
            if (deathNoise) deathNoise.gameObject.SetActive(!showResult);
            if (!showResult) DrawDeathNoise();
            Set(outcome, showResult);
            if (!outcomeGroup) return;
            outcomeGroup.alpha = Mathf.Clamp01((elapsed - DeathNoiseSeconds) / resultFadeSeconds);
            outcomeGroup.interactable = outcomeGroup.blocksRaycasts = outcomeGroup.alpha >= 1;
        }

        void Update()
        {
            if (!sideDirector.Simulating) return;
            foreach (var camera in cameras) camera.Tick(Time.deltaTime);
        }

        bool CanShock() => sideDirector.Working && office.PhoneOpen && ViewingShockCamera
            && phaseEnemy.Phase is >= 1 and <= 3 && sideDirector.Battery >= sideDirector.Tuning.shockCost;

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
            if (!sideDirector.Working || !office.PhoneOpen || index < 0 || index >= cameras.Length) return;
            if (index != cameraIndex) sideDirector.Audio.PlayCameraSwitch();
            cameraIndex = index;
            SetLive(index);
            SideLog.Info(this, showDebug, nameof(SelectCamera), cameras[index].name);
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
