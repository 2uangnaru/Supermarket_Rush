using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    internal sealed class LevelMapScrollRect : ScrollRect, IPointerDownHandler, IPointerUpHandler
    {
        internal Action ManualScroll, ManualMove;
        private int? dragPointer, pressedPointer;
        internal bool Dragging => dragPointer.HasValue;
        internal bool Interacting => Dragging || pressedPointer.HasValue;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || pressedPointer.HasValue) return;
            pressedPointer = eventData.pointerId;
            ManualScroll?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != pressedPointer) return;
            pressedPointer = null;
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            if (dragPointer.HasValue || eventData.button != PointerEventData.InputButton.Left) return;
            dragPointer = eventData.pointerId;
            ManualScroll?.Invoke();
            base.OnBeginDrag(eventData);
        }

        public override void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != dragPointer) return;
            base.OnDrag(eventData);
            ManualMove?.Invoke();
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != dragPointer) return;
            base.OnEndDrag(eventData);
            dragPointer = null;
            // Keep the inertia sampled by ScrollRect before the pointer was released.
        }

        public override void OnScroll(PointerEventData eventData)
        {
            if (Interacting) return;
            ManualScroll?.Invoke();
            base.OnScroll(eventData);
            ManualMove?.Invoke();
        }

        protected override void OnDisable()
        {
            dragPointer = null;
            pressedPointer = null;
            StopMovement();
            base.OnDisable();
        }
    }

    // Forward presses on the button itself so touching a node also cancels automatic movement.
    internal sealed class LevelMapNodeButton : Button
    {
        internal LevelMapScrollRect Scroll;

        public override void OnPointerDown(PointerEventData eventData)
        {
            Scroll.OnPointerDown(eventData);
            base.OnPointerDown(eventData);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            Scroll.OnPointerUp(eventData);
            base.OnPointerUp(eventData);
        }
    }
}
