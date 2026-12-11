using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    internal sealed class LevelMapScrollRect : ScrollRect
    {
        internal Action ManualScroll;
        private int? dragPointer;
        internal bool Dragging=>dragPointer.HasValue;

        public override void OnBeginDrag(PointerEventData eventData)
        {
            if(dragPointer.HasValue||eventData.button!=PointerEventData.InputButton.Left)return;
            dragPointer=eventData.pointerId;
            ManualScroll?.Invoke();
            base.OnBeginDrag(eventData);
        }

        public override void OnDrag(PointerEventData eventData)
        {
            if(eventData.pointerId==dragPointer)base.OnDrag(eventData);
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
            if(eventData.pointerId!=dragPointer)return;
            base.OnEndDrag(eventData);
            dragPointer=null;
        }

        public override void OnScroll(PointerEventData eventData)
        {
            ManualScroll?.Invoke();
            base.OnScroll(eventData);
        }

        protected override void OnDisable()
        {
            dragPointer=null;
            base.OnDisable();
        }
    }
}
