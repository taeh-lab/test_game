using StarterKit.Features.ObjectManipulation;
using StarterKit.Features.Overlays;
using UnityEngine;

namespace StarterKit.Features.ObjectComposition
{
    // Composition adapter only. Never handles raw pointer input or knows the window's content.
    public sealed class OverlayClickBinding : MonoBehaviour
    {
        public ManipulableObject input;
        public OpenableOverlay overlay;
        ManipulableObject subscribed;
        public void Bind(ManipulableObject source, OpenableOverlay window)
        {
            Unsubscribe(); input = source; overlay = window;
            if (isActiveAndEnabled) Subscribe();
        }
        void Subscribe()
        {
            if (subscribed == input) return;
            Unsubscribe(); subscribed = input;
            if (subscribed) subscribed.Changed += Receive;
        }
        void Unsubscribe() { if (subscribed) subscribed.Changed -= Receive; subscribed = null; }
        void Receive(ManipulationNotice notice)
        {
            if (notice.Phase == ManipulationPhase.Clicked && overlay) overlay.Open();
        }
        void OnEnable() { Subscribe(); }
        void OnDisable() { Unsubscribe(); }
        void OnDestroy() { Unsubscribe(); }
    }
}
