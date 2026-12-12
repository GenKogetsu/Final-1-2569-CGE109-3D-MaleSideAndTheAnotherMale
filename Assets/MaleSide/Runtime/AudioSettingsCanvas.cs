using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class AudioSettingsCanvas : MonoBehaviour
    {
        [SerializeField] AudioManager audioManager;
        [SerializeField] GameObject panel;
        [SerializeField] Slider bgm, sfx;
        [SerializeField] TMP_Text bgmValue, sfxValue;

        public bool IsOpen => panel.activeSelf;

        public void Open()
        {
            audioManager.PlayMenuConfirm();
            bgm.SetValueWithoutNotify(audioManager.BgmVolume);
            sfx.SetValueWithoutNotify(audioManager.SfxVolume);
            UpdateLabel(bgmValue, bgm.value);
            UpdateLabel(sfxValue, sfx.value);
            panel.SetActive(true);
        }

        public void Close()
        {
            audioManager.PlayMenuConfirm();
            panel.SetActive(false);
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

        static void UpdateLabel(TMP_Text label, float value) => label.text = $"{Mathf.RoundToInt(value * 100)}%";
    }
}
