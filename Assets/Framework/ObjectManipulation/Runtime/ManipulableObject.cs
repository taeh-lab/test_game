using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StarterKit.Features.ObjectManipulation
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class ManipulableObject : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] string objectKey;
        public ManipulationContext context;
        public MonoBehaviour guard;
        // A sample key is not a product definition or ownership record. Bind a real instance ID later.
        public string Key => objectKey;
        public event Action<ManipulationNotice> Changed;
        public void Bind(string key, ManipulationContext scope)
        {
            context?.Cancel(this); objectKey = key; context = scope;
        }
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && context)
                context.Press(this, e.pointerId, e.position, e.pressEventCamera);
        }
        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = true; }
        public void OnBeginDrag(PointerEventData e)
        {
            if (context && e.button == PointerEventData.InputButton.Left) context.BeginDrag(this, e.pointerId, e.position);
        }
        public void OnDrag(PointerEventData e) { if (context) context.Drag(this, e.pointerId, e.position); }
        public void OnPointerUp(PointerEventData e) { Release(e); }
        public void OnEndDrag(PointerEventData e) { Release(e); }
        void Release(PointerEventData e)
        {
            if (!context || e.button != PointerEventData.InputButton.Left) return;
            context.Release(this, e.pointerId, e.position,
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, e.position, e.pressEventCamera));
        }
        internal void Deliver(ManipulationNotice notice)
        {
            if (Changed == null) return;
            foreach (Action<ManipulationNotice> callback in Changed.GetInvocationList())
                try { callback(notice); } catch (Exception error) { Debug.LogException(error); }
        }
        void OnDisable() { context?.Cancel(this); }
    }
}
