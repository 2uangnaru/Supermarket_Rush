using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SupermarketRush.Mobile
{
    // One board hit surface; coordinates are resolved in the actual responsive grid rect.
    public sealed class EndlessRushPointer : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action<int, int> Gesture; // from, to; same index means tap
        private int pointer = int.MinValue;
        private Vector2 start;
        private int from = -1;
        private Rect initialRect;
        private RectTransform Rect => (RectTransform)transform;
        public void Cancel() { pointer = int.MinValue; from = -1; }
        private int Cell(Vector2 p)
        {
            var r = Rect.rect;
            if (!r.Contains(p) || r.width <= 0 || r.height <= 0) return -1;
            int col = Mathf.Clamp(Mathf.FloorToInt((p.x-r.xMin)/r.width*7),0,6);
            int row = Mathf.Clamp(Mathf.FloorToInt((r.yMax-p.y)/r.height*7),0,6);
            return row*7+col;
        }
        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) { Cancel(); return; }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect,e.position,e.pressEventCamera,out start)) return;
            from = Cell(start); if(from<0) return;
            pointer = e.pointerId; initialRect = Rect.rect;
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer || from < 0) return;
            var a = from; Cancel();
            if (Rect.rect != initialRect || !RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect,e.position,e.pressEventCamera,out var end)) return;
            if (Cell(end) < 0) return;
            var delta = end-start; var threshold = Mathf.Min(Rect.rect.width,Rect.rect.height)/7*.32f;
            if(delta.magnitude<threshold){Gesture?.Invoke(a,a);return;}
            var horizontal=Mathf.Abs(delta.x)>Mathf.Abs(delta.y);
            int row=a/7+(horizontal?0:delta.y>0?-1:1), col=a%7+(horizontal?delta.x>0?1:-1:0);
            if(row>=0&&row<7&&col>=0&&col<7)Gesture?.Invoke(a,row*7+col);
        }
        private void OnDisable()=>Cancel();
    }
}
