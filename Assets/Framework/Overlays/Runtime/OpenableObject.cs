using UnityEngine;
using UnityEngine.EventSystems;

namespace StarterKit.Features.Overlays
{
    public sealed class OpenableObject : MonoBehaviour, IPointerClickHandler
    {
        public OpenableOverlay overlay;
        // Also callable by an existing world-interaction adapter or a UnityEvent.
        public void Open() { if (overlay) overlay.Open(); }
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && !e.dragging) Open();
        }
    }
}
