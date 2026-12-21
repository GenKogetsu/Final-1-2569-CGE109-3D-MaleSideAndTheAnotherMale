using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class SettingsSelectableSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IPointerClickHandler, ISubmitHandler
    {
        // TMP clones the template toggle when opening the list.
        [SerializeField] AudioManager audioManager;
        [SerializeField] Selectable selectable;

        public void Initialize(AudioManager manager)
        {
            audioManager = manager;
            selectable = GetComponent<Selectable>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!selectable || !selectable.IsInteractable()) return;
            if (EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject)
                audioManager.PlayMenuSelect();
            else selectable.Select();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) PlayClick();
        }

        public void OnSubmit(BaseEventData eventData) => PlayClick();

        void PlayClick()
        {
            if ((selectable is TMPro.TMP_Dropdown || selectable is Toggle) && selectable.IsInteractable())
                audioManager.PlayMenuConfirm();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (audioManager && selectable && selectable.IsInteractable())
                audioManager.PlayMenuSelect();
        }
    }
}
