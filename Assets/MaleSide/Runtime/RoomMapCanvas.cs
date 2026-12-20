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
        [SerializeField] Color normal = new(.065f,.14f,.16f,.98f);
        [SerializeField] Color selected = new(.16f,.46f,.40f,1);
        [SerializeField] string selectedRoomFormat = "VIEWING  /  {0}";
        void Awake()
        {
            tab9.onClick.AddListener(()=>ShowFloor(9));
            tab10.onClick.AddListener(()=>ShowFloor(10));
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
            SetSelected(tab9, selectedFloor, floor == 9);
            SetSelected(tab10, selectedFloor, floor == 10);
        }

        void SetSelected(Button button, Sprite activeSprite, bool active)
        {
            if (activeSprite) button.image.overrideSprite = active ? activeSprite : null;
            else button.image.color = active ? selected : normal;
        }

        void LateUpdate()
        {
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
