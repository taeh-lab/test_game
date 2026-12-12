using UnityEngine;
using UnityEngine.EventSystems;

namespace StarterKit.Features.Inventory.UI
{
    // Input surface is the background cell. Foreground artwork never steals these events.
    public sealed class InventoryCell : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler,
        IEndDragHandler, IPointerEnterHandler, IPointerExitHandler, IDropHandler
    {
        public InventoryWidget widget;
        public int index;
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) widget.Click(index); }
        public void OnBeginDrag(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) widget.dragSession?.Begin(widget, index, e); }
        public void OnDrag(PointerEventData e) { widget.dragSession?.MovePointer(e); }
        public void OnEndDrag(PointerEventData e) { widget.dragSession?.End(e.pointerId); }
        public void OnPointerEnter(PointerEventData e) { widget.dragSession?.Preview(widget, index); }
        public void OnPointerExit(PointerEventData e) { widget.ClearPreview(); }
        public void OnDrop(PointerEventData e) { widget.dragSession?.Drop(widget, index, e.pointerId); }
    }
}
