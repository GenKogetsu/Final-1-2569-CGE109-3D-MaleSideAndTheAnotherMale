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
            label.rectTransform.anchoredPosition = Vector2.Lerp(label.rectTransform.anchoredPosition,
                origin + new Vector2(active ? highlightOffset : 0, 0), 1 - Mathf.Exp(-highlightSpeed * Time.unscaledDeltaTime));
        }
        public void OnPointerEnter(PointerEventData e) => OnPointerMove(e);

        public void OnPointerMove(PointerEventData e)
        {
            if (button.IsInteractable() && e.selectedObject != gameObject && !e.dragging)
                button.Select();
        }
    }
}
