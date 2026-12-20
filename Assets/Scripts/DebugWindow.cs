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
        void Start()
        {
            var director = FindAnyObjectByType<SideDirector>();
            if (!director || !panel) return;
            var root = (RectTransform)panel.transform;
            root.sizeDelta += new Vector2(0, 200);
            foreach (RectTransform child in root)
                child.anchoredPosition += Vector2.up * 100;

            Label(root, "UNLOCK & PLAY SIDE", -18);
            for (int i = 1; i <= SideTuning.FinalSide; i++)
            {
                int side = i;
                AddButton(root, side.ToString(), i - 1, SideTuning.FinalSide, -60,
                    () => director.DebugStartSide(side));
            }

            Label(root, "JUMPSCARE", -113);
            var ghosts = director.DebugThreats;
            for (int i = 0; i < ghosts.Count; i++)
            {
                var ghost = ghosts[i];
                AddButton(root, ghost.DisplayName, i, ghosts.Count, -155, () => director.DebugAttack(ghost));
            }
        }

        void Label(RectTransform parent, string title, float y)
        {
            var label = Instantiate(timeScaleValue, parent);
            label.name = label.text = title;
            label.rectTransform.sizeDelta = new Vector2(503, 30);
            label.rectTransform.anchoredPosition = Vector2.up * y;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 19;
            label.raycastTarget = false;
        }

        void AddButton(RectTransform root, string title, int index, int count, float y,
            UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = root.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(root, false);
            float step = 510f / count;
            rect.sizeDelta = new Vector2(step - 7, 44);
            rect.anchoredPosition = new Vector2((index + .5f) * step - 255, y);
            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.targetGraphic.color = new Color(.15f, .29f, .33f);
            Label(rect, title, 0);
            var caption = rect.GetChild(0).GetComponent<TMP_Text>();
            caption.rectTransform.sizeDelta = rect.sizeDelta - new Vector2(6, 0);
            caption.enableAutoSizing = true;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.fontSizeMin = 10;
            caption.fontSizeMax = 19;
            caption.color = Color.white;
            button.onClick.AddListener(() =>
            {
                panel.SetActive(false);
                if (Time.timeScale == 0) Time.timeScale = 1;
                action();
            });
        }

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
