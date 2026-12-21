using TMPro;
using Kogetsu.Library.DesignPatternCore;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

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
        [SerializeField] TMP_Text clock, sideLabel, battery, officeHint, cameraName, phase, ventA, ventB, result, reason;
        [SerializeField] TMP_Text shockLabel, pursuitLabel;
        [SerializeField] TMP_Text phoneBattery;
        [SerializeField] Button shock, lockA, lockB;
        [SerializeField] Sprite lockedDuctA, lockedDuctB;
        [SerializeField] bool showDebug;
        [SerializeField] PhonePresentation phonePresentation;
        [Header("Blackout and game over")]
        [SerializeField] BlackoutController blackout;
        [SerializeField] Button breakerReset;
        [SerializeField] TMP_Text resetLabel;
        [SerializeField] Image resetGauge;
        bool holdingReset;
        [SerializeField] RawImage liveFeed, deathNoise;
        [SerializeField] Material lowLightMaterial, deathNoiseMaterial, cctvSignalMaterial;
        [SerializeField] CanvasGroup outcomeGroup;
        [SerializeField] Image resultBanner;
        [SerializeField] TMP_Text lossStats;
        [SerializeField] Sprite completeBanner, lostBanner;
        [SerializeField, Min(.1f)] float resultFadeSeconds = .7f;
        const float GameOverDelay = 2f;
        Texture normalFeedTexture;
        RenderTexture lowLightFrame, deathNoiseFrame, signalFrame;
        Material signalMaterial;
        EventBus eventBus;
        float gameOverTime = -1;
        int gameOverBattery;
        string gameOverClock;
        [Header("UI Text")]
        [SerializeField] string pursuitFormat = "{0}  /  CONTAINMENT LOST";
        [SerializeField] string completeTitle = "Side complete", gameOverTitle = "Game over";
        [SerializeField] string unlockedFormat = "Side {0} is unlocked.", allCompleteText = "All seven Sides complete.";
        [SerializeField] string batteryText = "Battery";
        [SerializeField] string sideFormat = "SIDE {0:00}";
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
            if (breakerReset)
            {
                var trigger = breakerReset.gameObject.AddComponent<EventTrigger>();
                void Bind(EventTriggerType type, bool held)
                {
                    var entry = new EventTrigger.Entry { eventID = type };
                    entry.callback.AddListener(data =>
                    {
                        if (!held || data is PointerEventData pointer && pointer.button == PointerEventData.InputButton.Left)
                            holdingReset = held;
                    });
                    trigger.triggers.Add(entry);
                }
                Bind(EventTriggerType.PointerDown, true);
                Bind(EventTriggerType.PointerUp, false);
                Bind(EventTriggerType.PointerExit, false);
            }
            if (phase) phase.gameObject.SetActive(false);
            if (liveFeed) normalFeedTexture = liveFeed.texture;
            if (cctvSignalMaterial) signalMaterial = new Material(cctvSignalMaterial);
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
            holdingReset = false;
            SetLive(-1);
            if (eventBus) eventBus.Unsubscribe<GameoverEvent>(OnGameOver);
            if (liveFeed) liveFeed.texture = normalFeedTexture;
        }

        void OnDestroy()
        {
            ReleaseFrame(lowLightFrame);
            ReleaseFrame(signalFrame);
            ReleaseFrame(deathNoiseFrame);
            if (signalMaterial) Destroy(signalMaterial);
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
            gameOverBattery = sideDirector.BatteryPercent;
            gameOverClock = sideDirector.Clock;
            if (deathNoise) deathNoise.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            var status = sideDirector.Status;
            var working = sideDirector.Working;
            bool viewing = (working || status == SideStatus.Paused) && office.PhoneOpen && sideDirector.Battery > 0;
            Set(pause, status == SideStatus.Paused);
            Set(pursuit, status == SideStatus.Pursuit);
            UpdateOutcome(status);
            if (lossStats)
            {
                Set(lossStats.gameObject, status == SideStatus.Lost);
                if (status == SideStatus.Lost)
                    lossStats.text = $"TIME  {gameOverClock}     BATTERY  {BatteryDisplay.Format(gameOverBattery)}";
            }
            if (officeHint)
            {
                officeHint.text = controlsHint;
                officeHint.transform.parent.gameObject.SetActive(status == SideStatus.Lost);
            }
            Set(hud, working && !viewing);
            int percent = sideDirector.BatteryPercent;
            if (phonePresentation) phonePresentation.SetVisible(viewing, percent <= SideDirector.LowBatteryPercent);
            else Set(phone, viewing);
            SetLive(viewing ? cameraIndex : -1);
            UpdateBreaker(viewing && CurrentCamera.Number == 7);
            UpdateCctv(viewing);
            if (pursuitLabel) pursuitLabel.text = string.Format(pursuitFormat, phaseEnemy.LocationName.ToUpperInvariant());

            if (!working)
            {
                if (status == SideStatus.Survived)
                {
                    ShowResult(completeBanner, completeTitle);
                    reason.text = sideDirector.Side < SideTuning.FinalSide
                        ? string.Format(unlockedFormat, sideDirector.Side + 1) : allCompleteText;
                }
                else if (status == SideStatus.Lost)
                {
                    ShowResult(lostBanner, gameOverTitle);
                    reason.text = sideDirector.LossReason;
                }
                return;
            }

            clock.text = sideDirector.Clock;
            if (sideLabel) sideLabel.text = string.Format(sideFormat, sideDirector.Side);
            string charge = BatteryDisplay.Format(percent);
            battery.text = sideDirector.BlackoutActive
                ? $"{charge}   RESET POWER / CAM 07"
                : $"{batteryText} {charge}";
            if (phoneBattery) phoneBattery.text = battery.text;
            if (!viewing) return;

            var current = cameras[cameraIndex];
            cameraName.text = string.Format(cameraFormat, current.Number, current.Floor, current.RoomName);
            if (sideDirector.BlackoutActive)
                cameraName.text = current.Number == 7 ? "CAM 07  /  STAIR LANDING  /  BREAKER"
                    : $"CAM {current.Number:00}  /  POWER OFFLINE  ·  RESET AT CAM 07";
            Set(shockPanel, ViewingShockCamera);
            if (shockLabel) shockLabel.text = string.Format(shockFormat, phaseEnemy.LocationName.ToUpperInvariant());
            shock.interactable = CanShock();
            ShowVent(0, "A FRONT", lockA, ventA);
            ShowVent(1, "B SIDE", lockB, ventB);
        }

        void UpdateBreaker(bool viewing)
        {
            if (!breakerReset || !blackout) return;
            blackout.UpdateReset(viewing && holdingReset, Time.deltaTime);
            bool visible = viewing && blackout.ActiveOutage;
            Set(breakerReset.gameObject, visible);
            if (!visible)
            {
                holdingReset = false;
                return;
            }
            resetGauge.fillAmount = blackout.Progress;
            int percent = Mathf.FloorToInt(blackout.Progress * 100);
            resetLabel.text = breakerReset.image.sprite ? $"{percent}%" : $"Reset light   {percent}%";
        }

        void ShowResult(Sprite banner, string title)
        {
            bool useBanner = resultBanner && banner;
            if (resultBanner)
            {
                resultBanner.sprite = banner;
                resultBanner.enabled = useBanner;
            }
            result.enabled = !useBanner;
            if (!useBanner) result.text = title;
        }

        void UpdateCctv(bool viewing)
        {
            bool lowLight = viewing && sideDirector.BlackoutActive;
            if (viewing) CurrentCamera.SetLowLight(lowLight);
            if (!liveFeed || !normalFeedTexture) return;
            if (!viewing)
            {
                liveFeed.texture = normalFeedTexture;
                return;
            }
            Texture source = normalFeedTexture;
            if (lowLight && lowLightMaterial)
            {
                if (!lowLightFrame)
                {
                    lowLightFrame = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32);
                    lowLightFrame.name = "Blackout CCTV Frame";
                }
                Graphics.Blit(source, lowLightFrame, lowLightMaterial, 0);
                source = lowLightFrame;
            }
            if (signalMaterial)
            {
                if (!signalFrame)
                {
                    signalFrame = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32);
                    signalFrame.name = "CCTV Signal Frame";
                }
                signalMaterial.SetFloat("_SignalTime", Time.unscaledTime);
                Graphics.Blit(source, signalFrame, signalMaterial, 0);
                source = signalFrame;
            }
            liveFeed.texture = source;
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
            bool showResult = elapsed >= GameOverDelay;
            if (deathNoise) Set(deathNoise.gameObject, true);
            DrawDeathNoise();
            Set(outcome, showResult);
            if (!outcomeGroup) return;
            outcomeGroup.alpha = Mathf.SmoothStep(0, 1, (elapsed - GameOverDelay) / resultFadeSeconds);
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
            button.image.overrideSprite = locked ? (route == 0 ? lockedDuctA : lockedDuctB) : null;
            var colors = button.colors;
            colors.disabledColor = locked ? Color.white : new Color(.52f, .52f, .52f, .68f);
            button.colors = colors;
            button.interactable = !locked && !locking;
            label.enabled = locking || locked || !button.image.sprite;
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
            if (liveIndex >= 0 && cameras[liveIndex]) cameras[liveIndex].View(false);
            liveIndex = index;
            if (liveIndex >= 0) cameras[liveIndex].View(true);
        }

        static void Set(GameObject panel, bool visible)
        {
            if (panel.activeSelf != visible) panel.SetActive(visible);
        }
    }
}
