using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MaleSide
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler
    {
        [SerializeField] AudioManager audioManager;
        [SerializeField] float highlightOffset = 12f, highlightSpeed = 14f;
        TMP_Text label;
        Button button;
        Vector2 origin;
        bool highlighted;
        float highlightProgress;
        public void SetAudioManager(AudioManager manager) => audioManager = manager;
        void Awake()
        {
            button = GetComponent<Button>();
            label = GetComponentInChildren<TMP_Text>();
            if (label) origin = label.rectTransform.anchoredPosition;
        }
        void OnEnable() => highlighted = false;
        void Update()
        {
            if (!label) return;
            bool active = button.IsInteractable() && EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
            if (active && !highlighted && audioManager) audioManager.PlayMenuSelect();
            highlighted = active;
            highlightProgress = Mathf.MoveTowards(highlightProgress, active ? 1 : 0,
                highlightSpeed * Time.unscaledDeltaTime / 3f);
            label.rectTransform.anchoredPosition = origin + Vector2.right * (highlightOffset * Mathf.SmoothStep(0, 1, highlightProgress));
        }
        public void OnPointerEnter(PointerEventData e) => OnPointerMove(e);

        public void OnPointerMove(PointerEventData e)
        {
            if (button.IsInteractable() && e.selectedObject != gameObject && !e.dragging)
                button.Select();
        }
    }
}
