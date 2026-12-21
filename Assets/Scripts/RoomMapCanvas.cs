using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class RoomMapCanvas : MonoBehaviour
    {
        [Serializable] public sealed class RoomButton
        {
            public Button button;
            public int cameraIndex;
            public Sprite selectedSprite;
        }
        [SerializeField] SideCanvas cctv;
        [SerializeField] GameObject floor9, floor10;
        [SerializeField] Button tab9, tab10;
        [SerializeField] Sprite selectedFloor;
        [SerializeField] TMP_Text selectedRoom;
        [SerializeField] RoomButton[] rooms;
        int floor = 9, previous = -1;
        CanvasRenderer number9, number10;
        [SerializeField] Color normal = new(.065f,.14f,.16f,.98f);
        [SerializeField] Color selected = new(.16f,.46f,.40f,1);
        [SerializeField] string selectedRoomFormat = "VIEWING  /  {0}";
        void Awake()
        {
            tab9.onClick.AddListener(()=>ShowFloor(9));
            tab10.onClick.AddListener(()=>ShowFloor(10));
            number9 = tab9.GetComponentInChildren<TMP_Text>(true).canvasRenderer;
            number10 = tab10.GetComponentInChildren<TMP_Text>(true).canvasRenderer;
            foreach(var room in rooms)
            {
                var item=room;
                item.button.onClick.AddListener(()=>cctv.SelectCamera(item.cameraIndex));
            }
            ShowFloor(9);
        }
        public void ShowFloor(int value)
        {
            floor=value;
            floor9.SetActive(floor==9);floor10.SetActive(floor==10);
            SetFloorTab(tab9, number9, floor == 9);
            SetFloorTab(tab10, number10, floor == 10);
        }

        void SetFloorTab(Button tab, CanvasRenderer number, bool active)
        {
            SetSelected(tab, selectedFloor, active);
            tab.transition = active ? Selectable.Transition.None : Selectable.Transition.ColorTint;
            if (!active) return;
            tab.image.CrossFadeColor(Color.white, 0f, true, true);
            number.SetColor(Color.white);
        }

        void SetSelected(Button button, Sprite activeSprite, bool active)
        {
            if (activeSprite) button.image.overrideSprite = active ? activeSprite : null;
            else button.image.color = active ? selected : normal;
        }

        void LateUpdate()
        {
            // Match the button's Color Tint throughout its fade.
            if (floor != 9) number9.SetColor(tab9.image.canvasRenderer.GetColor());
            if (floor != 10) number10.SetColor(tab10.image.canvasRenderer.GetColor());
            int current=cctv.CameraIndex;
            if(current!=previous)
            {
                previous=current;
                ShowFloor(cctv.CurrentCamera.Floor);
                foreach (var room in rooms)
                    SetSelected(room.button, room.selectedSprite, room.cameraIndex == current);
                selectedRoom.text = string.Format(selectedRoomFormat, cctv.CurrentCamera.RoomName);
            }
        }
    }
}
