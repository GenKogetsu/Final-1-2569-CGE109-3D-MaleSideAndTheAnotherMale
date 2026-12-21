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
        [SerializeField] Button blackout, repairPower;

        public bool IsOpen => panel && panel.activeSelf;

        void Awake()
        {
            if (panel) panel.SetActive(false);
#if UNITY_EDITOR
            blackout.onClick.AddListener(() => SetPower(true));
            repairPower.onClick.AddListener(() => SetPower(false));
#endif
        }

#if UNITY_EDITOR
        void SetPower(bool outage)
        {
            if (Time.timeScale == 0) Time.timeScale = 1;
            director.DebugPower(outage);
        }
#endif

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
        public bool Tick(OfficeControls office, bool closeRequested)
        {
            if (IsOpen && closeRequested)
            {
                panel.SetActive(false);
                office.SyncCursor();
                return true;
            }
            if (Keyboard.current != null && Keyboard.current.slashKey.wasPressedThisFrame)
            {
                panel.SetActive(!IsOpen);
                office.SyncCursor();
            }
            if (!IsOpen) return false;
            timeScale.SetValueWithoutNotify(Time.timeScale);
            timeScaleValue.text = $"{Time.timeScale:0.00}x";
            return true;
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
