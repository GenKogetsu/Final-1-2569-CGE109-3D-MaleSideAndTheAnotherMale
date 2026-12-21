using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class AudioSettingsCanvas : MonoBehaviour
    {
        [SerializeField] AudioManager audioManager;
        [SerializeField] GameObject panel;
        [SerializeField] Slider look, fov, master, bgm, sfx;
        [SerializeField] TMP_Text lookValue, fovValue, masterValue, bgmValue, sfxValue;
        [SerializeField] Camera playerCamera;
        [SerializeField] Button back, pauseSettings;
        [SerializeField] CanvasGroup pauseGroup;
        [SerializeField] string valueFormat = "{0}%";
        const string LookKey = "MaleSide.Controls.LookSensitivity";
        const string FovKey = "MaleSide.Controls.VerticalFov";
        public float LookMultiplier { get; private set; } = 1f;
        DisplaySettings display;
        bool pending;
        float savedLook, savedFov, savedMaster, savedBgm, savedSfx;
        public System.Action Closed;

        void Awake()
        {
            LookMultiplier = Mathf.Clamp(PlayerPrefs.GetFloat(LookKey, 1f), look.minValue, look.maxValue);
            look.SetValueWithoutNotify(LookMultiplier);
            look.onValueChanged.AddListener(SetLook);
            fov.SetValueWithoutNotify(PlayerPrefs.GetFloat(FovKey, 65));
            ApplyFov(fov.value);
            fov.onValueChanged.AddListener(SetFov);
            master.onValueChanged.AddListener(SetMaster);
            bgm.onValueChanged.AddListener(SetBgm);
            sfx.onValueChanged.AddListener(SetSfx);
            back.onClick.AddListener(Close);
            display = panel.GetComponent<DisplaySettings>();
            panel.SetActive(false);
        }

        void Start()
        {
            display.Initialize();
            display.CloseRequested = CloseConfirmed;
            display.HasOtherPendingChanges = () => pending;
            display.ApplyOtherSettings = ApplyPending;
            display.RevertOtherSettings = RevertPending;
            foreach (var selectable in panel.GetComponentsInChildren<Selectable>(true))
            {
                if (selectable.TryGetComponent<MenuButtonFeedback>(out var feedback))
                {
                    feedback.SetAudioManager(audioManager);
                    continue;
                }
                var sound = selectable.gameObject.AddComponent<SettingsSelectableSound>();
                sound.Initialize(audioManager);
            }
            foreach (var button in panel.GetComponentsInChildren<Button>(true))
            {
                if (button == back) continue;
                button.onClick.AddListener(audioManager.PlayMenuConfirm);
            }
        }

        void Update() => display.Tick();

        void ApplyFov(float value)
        {
            if (playerCamera) playerCamera.fieldOfView = value;
            fovValue.text = value.ToString("0") + "°";
        }

        void SetFov(float value)
        {
            fovValue.text = value.ToString("0") + "°";
            pending = true;
        }

        void SetLook(float value)
        {
            UpdateLabel(lookValue, value);
            pending = true;
        }

        void SetMaster(float value)
        {
            UpdateLabel(masterValue, value);
            pending = true;
        }
        public bool IsOpen => panel.activeSelf;

        void SetPauseVisible(bool visible)
        {
            if (!pauseGroup) return;
            pauseGroup.alpha = visible ? 1 : 0;
            pauseGroup.interactable = visible;
            pauseGroup.blocksRaycasts = visible;
        }

        public void Open()
        {
            SetPauseVisible(false);
            savedLook = LookMultiplier;
            savedFov = PlayerPrefs.GetFloat(FovKey, 65);
            savedMaster = audioManager.MasterVolume;
            savedBgm = audioManager.BgmVolume;
            savedSfx = audioManager.SfxVolume;
            look.SetValueWithoutNotify(savedLook);
            fov.SetValueWithoutNotify(savedFov);
            master.SetValueWithoutNotify(savedMaster);
            UpdateLabel(lookValue, look.value);
            fovValue.text = fov.value.ToString("0") + "°";
            UpdateLabel(masterValue, master.value);
            audioManager.PlayMenuConfirm();
            bgm.SetValueWithoutNotify(savedBgm);
            sfx.SetValueWithoutNotify(savedSfx);
            UpdateLabel(bgmValue, bgm.value);
            UpdateLabel(sfxValue, sfx.value);
            pending = false;
            panel.SetActive(true);
            look.Select();
        }

        public void Close()
        {
            audioManager.PlayMenuConfirm();
            if (display.ConfirmBack()) return;
            CloseConfirmed();
        }

        void CloseConfirmed()
        {
            display.RevertPending();
            RevertPending();
            panel.SetActive(false);
            SetPauseVisible(true);
            if (pauseSettings) pauseSettings.Select();
            Closed?.Invoke();
        }

        public void SetBgm(float value)
        {
            UpdateLabel(bgmValue, value);
            pending = true;
        }

        public void SetSfx(float value)
        {
            UpdateLabel(sfxValue, value);
            pending = true;
        }

        void ApplyPending()
        {
            LookMultiplier = look.value;
            PlayerPrefs.SetFloat(LookKey, LookMultiplier);
            ApplyFov(fov.value);
            PlayerPrefs.SetFloat(FovKey, fov.value);
            audioManager.SetMasterVolume(master.value);
            audioManager.SetBgmVolume(bgm.value);
            audioManager.SetSfxVolume(sfx.value);
            PlayerPrefs.Save();
            savedLook = look.value;
            savedFov = fov.value;
            savedMaster = master.value;
            savedBgm = bgm.value;
            savedSfx = sfx.value;
            pending = false;
        }

        void RevertPending()
        {
            if (!pending) return;
            look.SetValueWithoutNotify(savedLook);
            fov.SetValueWithoutNotify(savedFov);
            master.SetValueWithoutNotify(savedMaster);
            bgm.SetValueWithoutNotify(savedBgm);
            sfx.SetValueWithoutNotify(savedSfx);
            UpdateLabel(lookValue, look.value);
            fovValue.text = fov.value.ToString("0") + "°";
            UpdateLabel(masterValue, master.value);
            UpdateLabel(bgmValue, bgm.value);
            UpdateLabel(sfxValue, sfx.value);
            pending = false;
        }

        void UpdateLabel(TMP_Text label, float value) => label.text = string.Format(valueFormat, Mathf.RoundToInt(value * 100));
    }
}
