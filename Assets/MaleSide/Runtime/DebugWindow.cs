using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class DebugWindow : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Slider timeScale;
        [SerializeField] TMP_Text timeScaleValue;

        public bool IsOpen => panel && panel.activeSelf;

        void Awake()
        {
            if (panel) panel.SetActive(false);
        }

#if UNITY_EDITOR
        public void Tick(OfficeControls office)
        {
            if (Keyboard.current != null && Keyboard.current.slashKey.wasPressedThisFrame)
            {
                panel.SetActive(!IsOpen);
                office.SyncCursor();
            }
            if (!IsOpen) return;
            timeScale.SetValueWithoutNotify(Time.timeScale);
            timeScaleValue.text = $"{Time.timeScale:0.00}x";
        }
#endif

        public void SetTimeScale(float value)
        {
#if UNITY_EDITOR
            Time.timeScale = Mathf.Clamp(value, 0, 10);
#endif
        }

        void OnDestroy()
        {
#if UNITY_EDITOR
            Time.timeScale = 1;
#endif
        }
    }
}
