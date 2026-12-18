using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gatekeeper
{
    // Pointer coordinates are always measured in the receiving sheet, including letterboxed windows.
    // Buttons keep their normal click and Submit paths. A completed drag must never also click.
    [RequireComponent(typeof(Button))]
    public sealed class DeskGesture : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Func<bool> ready;
        public Action<PointerEventData> begin,move,release;
        int? pointer;
        public void OnBeginDrag(PointerEventData e)
        {
            e.eligibleForClick=false;
            if(pointer.HasValue || e.button!=PointerEventData.InputButton.Left || !GetComponent<Button>().IsInteractable() || !ready())return;
            pointer=e.pointerId;
            begin?.Invoke(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if(pointer==e.pointerId && ready())move?.Invoke(e);
        }
        public void OnEndDrag(PointerEventData e)
        {
            if(pointer!=e.pointerId)return;
            pointer=null;
            if(ready())release?.Invoke(e);
        }
        void OnDisable(){pointer=null;}
        public static Vector2 Local(RectTransform r,PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(r,e.position,e.pressEventCamera,out var p);
            return p;
        }
        public static bool Over(RectTransform r,PointerEventData e) =>
            RectTransformUtility.RectangleContainsScreenPoint(r,e.position,e.pressEventCamera);
    }
}
