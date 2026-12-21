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
#if UNITY_EDITOR
            if (!panel) return;
            var rect = (RectTransform)panel.transform;
            rect.sizeDelta += new Vector2(0, 60);
            foreach (RectTransform child in rect) child.anchoredPosition += Vector2.up * 30;
            var template = panel.GetComponentInChildren<Button>(true);
            AddPowerButton(template, "BLACKOUT", -128, true);
            AddPowerButton(template, "REPAIR POWER", 128, false);
#endif
        }

#if UNITY_EDITOR
        void AddPowerButton(Button template, string title, float x, bool outage)
        {
            var button = Instantiate(template, panel.transform);
            button.name = title;
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, -187);
            rect.sizeDelta = new Vector2(246, 44);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.text = title;
            label.enableAutoSizing = true;
            label.fontSizeMax = 19;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() =>
            {
                if (Time.timeScale == 0) Time.timeScale = 1;
                director.DebugPower(outage);
            });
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
