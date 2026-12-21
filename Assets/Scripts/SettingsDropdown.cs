using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class SettingsDropdown : MonoBehaviour
    {
        [SerializeField] Button header, dismiss;
        [SerializeField] TMP_Text caption;
        [SerializeField] ScrollRect list;
        Button[] items;
        string[] labels;
        int selected;

        internal string[] Initialize(Action<int> choose)
        {
            list.gameObject.SetActive(false);
            items = list.content.GetComponentsInChildren<Button>(true);
            labels = items.Select(item => item.GetComponentInChildren<TMP_Text>(true).text).ToArray();
            header.onClick.AddListener(Open);
            dismiss.onClick.AddListener(Close);
            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                items[i].onClick.AddListener(() =>
                {
                    if (selected != index) choose(index);
                    ShowValue(index);
                    Close();
                });
            }
            return labels;
        }

        internal void ShowValue(int index, string lockedText = null)
        {
            selected = index;
            header.interactable = lockedText == null;
            caption.text = lockedText ?? labels[index];
        }

        void Open()
        {
            foreach (var other in transform.parent.GetComponentsInChildren<SettingsDropdown>())
                if (other != this) other.list.gameObject.SetActive(false);
            transform.SetAsLastSibling();
            list.gameObject.SetActive(true);
            // Nested canvases can inherit the parent order when re-enabled.
            var popup = list.GetComponent<Canvas>();
            popup.overrideSorting = true;
            popup.sortingLayerID = popup.rootCanvas.sortingLayerID;
            popup.sortingOrder = 30000;
            Canvas.ForceUpdateCanvases();
            list.StopMovement();
            list.verticalNormalizedPosition = 1f - (float)selected / Mathf.Max(1, items.Length - 1);
            items[selected].Select();
        }

        void Close()
        {
            list.gameObject.SetActive(false);
            header.Select();
        }

        internal bool Dismiss()
        {
            if (!list.gameObject.activeSelf) return false;
            Close();
            return true;
        }
    }
}
