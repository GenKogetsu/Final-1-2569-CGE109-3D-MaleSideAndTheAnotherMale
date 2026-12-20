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
        [SerializeField] SideDirector director;

        public bool IsOpen => panel && panel.activeSelf;

        void Awake()
        {
            if (panel) panel.SetActive(false);
        }

        public void StartSide(int side)
        {
#if UNITY_EDITOR
            panel.SetActive(false);
            if (Time.timeScale == 0) Time.timeScale = 1;
            director.DebugStartSide(side);
#endif
        }

        public void Attack(Threat threat)
        {
#if UNITY_EDITOR
            panel.SetActive(false);
            if (Time.timeScale == 0) Time.timeScale = 1;
            director.DebugAttack(threat);
#endif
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
