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

        void Awake()
        {
            LookMultiplier = Mathf.Clamp(PlayerPrefs.GetFloat(LookKey, 1f), look.minValue, look.maxValue);
            look.onValueChanged.AddListener(SetLook);
            fov.SetValueWithoutNotify(PlayerPrefs.GetFloat(FovKey, 65));
            ApplyFov(fov.value);
            fov.onValueChanged.AddListener(SetFov);
            master.onValueChanged.AddListener(SetMaster);
            bgm.onValueChanged.AddListener(SetBgm);
            sfx.onValueChanged.AddListener(SetSfx);
            back.onClick.AddListener(Close);
            display = gameObject.AddComponent<DisplaySettings>();
            display.Init(back);
        }

        void ApplyFov(float value)
        {
            if (playerCamera) playerCamera.fieldOfView = value;
            fovValue.text = value.ToString("0") + "°";
        }

        void SetFov(float value)
        {
            ApplyFov(value);
            PlayerPrefs.SetFloat(FovKey, value);
        }

        void SetLook(float value)
        {
            LookMultiplier = value;
            PlayerPrefs.SetFloat(LookKey, value);
            UpdateLabel(lookValue, value);
        }

        void SetMaster(float value)
        {
            audioManager.SetMasterVolume(value);
            UpdateLabel(masterValue, value);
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
            look.SetValueWithoutNotify(LookMultiplier);
            master.SetValueWithoutNotify(audioManager.MasterVolume);
            UpdateLabel(lookValue, look.value);
            UpdateLabel(masterValue, master.value);
            audioManager.PlayMenuConfirm();
            bgm.SetValueWithoutNotify(audioManager.BgmVolume);
            sfx.SetValueWithoutNotify(audioManager.SfxVolume);
            UpdateLabel(bgmValue, bgm.value);
            UpdateLabel(sfxValue, sfx.value);
            panel.SetActive(true);
            look.Select();
        }

        public void Close()
        {
            display.RevertPending();
            audioManager.PlayMenuConfirm();
            panel.SetActive(false);
            SetPauseVisible(true);
            if (pauseSettings) pauseSettings.Select();
            PlayerPrefs.Save();
        }

        public void SetBgm(float value)
        {
            audioManager.SetBgmVolume(value);
            UpdateLabel(bgmValue, value);
        }

        public void SetSfx(float value)
        {
            audioManager.SetSfxVolume(value);
            UpdateLabel(sfxValue, value);
        }

        void UpdateLabel(TMP_Text label, float value) => label.text = string.Format(valueFormat, Mathf.RoundToInt(value * 100));
    }
}
