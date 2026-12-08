using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MaleSide
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        TMP_Text label;
        Button button;
        Vector2 origin;
        bool hovered, selected;
        void Awake()
        {
            button = GetComponent<Button>();
            label = GetComponentInChildren<TMP_Text>();
            if (label) origin = label.rectTransform.anchoredPosition;
        }
        void OnEnable() { hovered = selected = false; }
        void Update()
        {
            if (!label) return;
            bool active = button.IsInteractable() && (hovered || selected);
            label.rectTransform.anchoredPosition = Vector2.Lerp(label.rectTransform.anchoredPosition,
                origin + new Vector2(active ? 12 : 0, 0), 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
        }
        public void OnPointerEnter(PointerEventData e) => hovered = true;
        public void OnPointerExit(PointerEventData e) => hovered = false;
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;
    }
}
