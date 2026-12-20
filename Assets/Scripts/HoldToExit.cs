using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MaleSide
{
    [RequireComponent(typeof(Button))]
    public sealed class HoldToExit : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField, Min(.25f)] float holdSeconds = 2;
        [SerializeField] RectTransform fill;
        [SerializeField] float resetSpeed = 4f;
        [SerializeField] UnityEvent completed = new();
        float elapsed;
        float resetStart, resetProgress;
        bool pointerHeld, fired;
        public float Progress { get; private set; }
        public UnityEvent Completed => completed;
        public void OnPointerDown(PointerEventData data)
        {
            if(data.button==PointerEventData.InputButton.Left && GetComponent<Button>().IsInteractable())pointerHeld=true;
        }
        public void OnPointerUp(PointerEventData data)=>Cancel();
        public void OnPointerExit(PointerEventData data)=>Cancel();
        void Cancel(){pointerHeld=false;elapsed=0;fired=false;}
        void OnDisable(){Cancel();Progress=0;resetStart=resetProgress=0;if(fill)fill.anchorMax=new Vector2(0,1);}
        void Update()
        {
            bool selected=EventSystem.current && EventSystem.current.currentSelectedGameObject==gameObject;
            bool keyHeld=selected && ((Keyboard.current!=null && (Keyboard.current.enterKey.isPressed || Keyboard.current.spaceKey.isPressed)) ||
                (Gamepad.current!=null && Gamepad.current.buttonSouth.isPressed));
            bool holding=GetComponent<Button>().IsInteractable() && (pointerHeld||keyHeld);
            if(holding && !fired)elapsed+=Time.unscaledDeltaTime;
            if(!holding){elapsed=0;fired=false;}
            float target=holding?Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/holdSeconds)):0;
            if (holding)
            {
                Progress = target;
                resetStart = Progress;
                resetProgress = 0;
            }
            else
            {
                resetProgress = Mathf.MoveTowards(resetProgress, 1, Time.unscaledDeltaTime * resetSpeed / Mathf.Max(resetStart, .0001f));
                Progress = Mathf.SmoothStep(resetStart, 0, resetProgress);
            }
            if(fill)fill.anchorMax=new Vector2(Progress,1);
            if(!fired && holding && elapsed>=holdSeconds){fired=true;completed.Invoke();}
        }
    }
}
