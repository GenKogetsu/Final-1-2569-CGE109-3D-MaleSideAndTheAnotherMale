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
        }
        [SerializeField] ShiftCanvas cctv;
        [SerializeField] GameObject floor9, floor10;
        [SerializeField] Button tab9, tab10;
        [SerializeField] TMP_Text selectedRoom;
        [SerializeField] RoomButton[] rooms;
        int floor = 9, previous = -1;
        static readonly Color Normal = new(.065f,.14f,.16f,.98f);
        static readonly Color Selected = new(.16f,.46f,.40f,1);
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
            tab9.image.color=floor==9?Selected:Normal;tab10.image.color=floor==10?Selected:Normal;
        }
        void LateUpdate()
        {
            int current=cctv.CameraIndex;
            if(current!=previous)
            {
                previous=current;
                ShowFloor(cctv.CurrentCamera.Floor);
            }
            selectedRoom.text=$"VIEWING  /  {cctv.CurrentCamera.RoomName}";
            foreach(var room in rooms)room.button.image.color=room.cameraIndex==current?Selected:Normal;
        }
    }
}
